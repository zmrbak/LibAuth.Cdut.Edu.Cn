using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Configuration;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Http;

namespace LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Caching;

/// <summary>
/// LSP 接口响应的进程内缓存：按「HTTP 方法 + 相对路径（含查询串）+ 请求体 + 响应类型」缓存，
/// 供全应用所有经 <c>LibspApiClient</c> 的只读请求共享。
/// <para>
/// 每条缓存关联一组用户标签（如账号/条码号/用户 ID），支持 <see cref="InvalidateByTag"/> 按用户立即失效；
/// 并记录 <see cref="LibspCachedResponse{T}.FetchedAt"/>（实际从 LSP 拉取的 UTC 时刻），命中时原样返回。
/// 仅缓存成功且 <c>Data != null</c> 的响应；同 key 并发未命中时合并请求避免击穿；
/// 过期时间由 <see cref="LibspOptions.CacheMinutes"/> 配置（默认 5 分钟，0 表示禁用）。
/// </para>
/// </summary>
public sealed class LibspResponseCache(IMemoryCache memoryCache, IOptions<LibspOptions> options, TimeProvider? timeProvider = null)
{
    private readonly ConcurrentDictionary<string, Lazy<Task<object>>> _inFlightRequests = new();
    private readonly ConcurrentDictionary<string, HashSet<string>> _keysByTag = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, HashSet<string>> _tagsByKey = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, int> _tagGenerations = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _indexLock = new();
    private readonly TimeSpan _duration = TimeSpan.FromMinutes(Math.Max(0, options.Value.CacheMinutes));
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    /// <summary>缓存是否启用。</summary>
    public bool IsEnabled => _duration > TimeSpan.Zero;

    /// <summary>构造缓存键：覆盖方法、路径（含查询串）、请求体与响应类型，避免不同请求串味。</summary>
    public static string BuildKey(HttpMethod method, string relativePath, string? body, Type responseType)
        => $"Libsp:{method.Method}:{relativePath}:{body ?? string.Empty}:{responseType.FullName}";

    /// <summary>读取缓存或调用工厂加载并缓存，仅返回响应体。</summary>
    public async Task<LibspApiResponse<T>> GetOrAddAsync<T>(
        string key,
        bool useCache,
        IReadOnlyCollection<string> requestTags,
        Func<LibspApiResponse<T>, IReadOnlyCollection<string>> tagsExtractor,
        Func<CancellationToken, Task<LibspApiResponse<T>>> factory,
        CancellationToken cancellationToken)
        => (await GetOrAddWithMetaAsync(key, useCache, requestTags, tagsExtractor, factory, cancellationToken)).Response;

    /// <summary>
    /// 读取缓存或调用工厂加载并缓存，返回携 <see cref="LibspCachedResponse{T}.FetchedAt"/> 的条目。
    /// <paramref name="useCache"/> 为 false 时跳过读取、直接刷新，但成功结果仍写入缓存。
    /// <paramref name="requestTags"/> 请求级用户标签，在进入时快照代际，防止失效期间在途响应写回旧值。
    /// <paramref name="tagsExtractor"/> 在成功响应后提取额外标签（如响应中的账号/条码号），用于按用户失效。
    /// </summary>
    public async Task<LibspCachedResponse<T>> GetOrAddWithMetaAsync<T>(
        string key,
        bool useCache,
        IReadOnlyCollection<string> requestTags,
        Func<LibspApiResponse<T>, IReadOnlyCollection<string>> tagsExtractor,
        Func<CancellationToken, Task<LibspApiResponse<T>>> factory,
        CancellationToken cancellationToken)
    {
        var startGenerations = requestTags.ToDictionary(tag => tag, tag => _tagGenerations.GetValueOrDefault(tag));

        if (!IsEnabled || !useCache)
        {
            return await LoadAndCacheAsync(key, requestTags, startGenerations, tagsExtractor, factory, cancellationToken);
        }

        if (memoryCache.TryGetValue(key, out LibspCachedResponse<T>? cached) && cached is not null)
        {
            return cached;
        }

        var lazyRequest = _inFlightRequests.GetOrAdd(
            key,
            _ => new Lazy<Task<object>>(
                async () => (object)await LoadAndCacheAsync(
                    key, requestTags, startGenerations, tagsExtractor, factory, cancellationToken),
                LazyThreadSafetyMode.ExecutionAndPublication));

        try
        {
            return (LibspCachedResponse<T>)await lazyRequest.Value;
        }
        finally
        {
            _inFlightRequests.TryRemove(new KeyValuePair<string, Lazy<Task<object>>>(key, lazyRequest));
        }
    }

    /// <summary>
    /// 立即失效指定标签关联的全部缓存（如用户注销后按账号失效其所有缓存），
    /// 同时移除进行中的请求并递增标签代数，避免并发在途响应写回旧值。
    /// </summary>
    public void InvalidateByTag(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag))
        {
            return;
        }

        _tagGenerations.AddOrUpdate(tag, 1, (_, generation) => generation + 1);

        string[] keys;
        lock (_indexLock)
        {
            if (!_keysByTag.TryGetValue(tag, out var keySet))
            {
                return;
            }

            keys = keySet.ToArray();
            _keysByTag.TryRemove(tag, out _);
        }

        foreach (var key in keys)
        {
            memoryCache.Remove(key);
            _inFlightRequests.TryRemove(key, out _);
        }
    }

    /// <summary>调用后端，仅当响应成功、Data 非空且未被失效时写入缓存并建立标签索引。</summary>
    private async Task<LibspCachedResponse<T>> LoadAndCacheAsync<T>(
        string key,
        IReadOnlyCollection<string> requestTags,
        Dictionary<string, int> startGenerations,
        Func<LibspApiResponse<T>, IReadOnlyCollection<string>> tagsExtractor,
        Func<CancellationToken, Task<LibspApiResponse<T>>> factory,
        CancellationToken cancellationToken)
    {
        var response = await factory(cancellationToken);
        var fetchedAt = _timeProvider.GetUtcNow();
        var entry = new LibspCachedResponse<T>(response, fetchedAt);
        if (!IsEnabled || !response.Success || response.Data is null)
        {
            return entry;
        }

        // 请求期间若任一请求级标签已失效，放弃写回，防止脏缓存。
        if (startGenerations.Any(entryTag => _tagGenerations.GetValueOrDefault(entryTag.Key) != entryTag.Value))
        {
            return entry;
        }

        var tags = requestTags.Concat(tagsExtractor(response))
            .Where(tag => !string.IsNullOrWhiteSpace(tag))
            .Select(tag => tag.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var entryOptions = new MemoryCacheEntryOptions()
            .SetAbsoluteExpiration(_duration)
            .RegisterPostEvictionCallback((evictedKey, _, _, _) => RemoveKeyIndex((string)evictedKey));
        memoryCache.Set(key, entry, entryOptions);

        lock (_indexLock)
        {
            foreach (var tag in tags)
            {
                _keysByTag.GetOrAdd(tag, _ => new HashSet<string>(StringComparer.Ordinal)).Add(key);
            }

            _tagsByKey[key] = new HashSet<string>(tags, StringComparer.OrdinalIgnoreCase);
        }

        return entry;
    }

    /// <summary>缓存项过期或被移除时清理标签索引，避免索引无界增长。</summary>
    private void RemoveKeyIndex(string key)
    {
        lock (_indexLock)
        {
            if (!_tagsByKey.TryRemove(key, out var tags))
            {
                return;
            }

            foreach (var tag in tags)
            {
                if (_keysByTag.TryGetValue(tag, out var keys))
                {
                    keys.Remove(key);
                    if (keys.Count == 0)
                    {
                        _keysByTag.TryRemove(tag, out _);
                    }
                }
            }
        }
    }
}
