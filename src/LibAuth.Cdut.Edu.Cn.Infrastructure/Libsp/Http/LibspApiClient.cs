using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using LibAuth.Cdut.Edu.Cn.Application.Common;
using LibAuth.Cdut.Edu.Cn.Application.Readers;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Authentication;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Caching;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Configuration;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Endpoints;

namespace LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Http;

/// <summary>
/// 带 OAuth Bearer 认证的 LSP HTTP 客户端（支持 GET / POST），并在只读端点统一应用响应缓存。
/// <para>
/// 负责：
/// <list type="bullet">
///   <item><description>获取并自动附带 access_token；</description></item>
///   <item><description>统一 JSON 序列化与 LSP 请求头；</description></item>
///   <item><description>收到 401 时清除缓存 token 并重试一次；</description></item>
///   <item><description>把网络异常/超时转换为 <see cref="LibspApiException"/>；</description></item>
///   <item><description>对 <see cref="LibspApiEndpoints.IsCacheable"/> 命中的只读端点按请求内容缓存成功响应，并关联用户标签。</description></item>
/// </list>
/// </para>
/// </summary>
public sealed class LibspApiClient(
    HttpClient httpClient,
    LibspTokenProvider tokenProvider,
    IOptions<LibspOptions> options,
    LibspApiResponseParser responseParser,
    LibspResponseCache responseCache)
{
    /// <summary>请求体序列化配置：忽略 null 字段，避免把可选参数以 null 发送。</summary>
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>请求中可作为用户标签的字段名。</summary>
    private static readonly HashSet<string> UserTagFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "primaryId", "fieldValue", "accountId", "readerID"
    };

    private readonly LibspOptions _options = options.Value;

    /// <summary>
    /// 向指定 LSP 相对路径发送 JSON POST 请求并解析统一响应。
    /// </summary>
    /// <param name="relativePath">LSP 接口相对路径（如 <c>/open/fu/userinfo/basicinfo/</c>）。</param>
    /// <param name="payload">请求体对象。</param>
    /// <param name="useCache">只读端点是否优先读缓存；false 时跳过读取、刷新缓存。</param>
    public async Task<LibspApiResponse<T>> PostAsync<T>(
        string relativePath,
        object payload,
        CancellationToken cancellationToken = default,
        bool useCache = true)
        => (await SendAsync<T>(HttpMethod.Post, relativePath, payload, useCache, cancellationToken)).Response;

    /// <summary>与 <see cref="PostAsync{T}"/> 相同，但额外返回数据实际从 LSP 拉取的时刻。</summary>
    public Task<LibspCachedResponse<T>> PostWithMetaAsync<T>(
        string relativePath,
        object payload,
        CancellationToken cancellationToken = default,
        bool useCache = true)
        => SendAsync<T>(HttpMethod.Post, relativePath, payload, useCache, cancellationToken);

    /// <summary>
    /// 向指定 LSP 相对路径发送 GET 请求并解析统一响应。
    /// </summary>
    /// <param name="relativePath">LSP 接口相对路径（可含查询串，如 <c>/open/extendField/getExtendInfoByPrimaryId/?primaryId=xxx</c>）。</param>
    /// <param name="useCache">只读端点是否优先读缓存；false 时跳过读取、刷新缓存。</param>
    public async Task<LibspApiResponse<T>> GetAsync<T>(
        string relativePath,
        CancellationToken cancellationToken = default,
        bool useCache = true)
        => (await SendAsync<T>(HttpMethod.Get, relativePath, null, useCache, cancellationToken)).Response;

    /// <summary>与 <see cref="GetAsync{T}"/> 相同，但额外返回数据实际从 LSP 拉取的时刻。</summary>
    public Task<LibspCachedResponse<T>> GetWithMetaAsync<T>(
        string relativePath,
        CancellationToken cancellationToken = default,
        bool useCache = true)
        => SendAsync<T>(HttpMethod.Get, relativePath, null, useCache, cancellationToken);

    private async Task<LibspCachedResponse<T>> SendAsync<T>(
        HttpMethod method,
        string relativePath,
        object? payload,
        bool useCache,
        CancellationToken cancellationToken)
    {
        // 写操作（注销、扩展字段修改）与不可缓存端点直接请求，不进入缓存。
        if (!LibspApiEndpoints.IsCacheable(relativePath))
        {
            var response = await SendCoreAsync<T>(method, relativePath, payload, cancellationToken);
            return new LibspCachedResponse<T>(response, DateTimeOffset.UtcNow);
        }

        var body = payload is null ? null : JsonSerializer.Serialize(payload, payload.GetType(), JsonOptions);
        var cacheKey = LibspResponseCache.BuildKey(method, relativePath, body, typeof(T));
        var requestTags = ExtractRequestTags(relativePath, body);
        return await responseCache.GetOrAddWithMetaAsync(
            cacheKey,
            useCache,
            requestTags,
            response => ExtractResponseTags(response.Data),
            token => SendCoreAsync<T>(method, relativePath, payload, token),
            cancellationToken);
    }

    /// <summary>从查询串与请求体中提取用户标签，用于注销后精确失效该用户缓存。</summary>
    private static IReadOnlyCollection<string> ExtractRequestTags(string relativePath, string? body)
    {
        var tags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var queryIndex = relativePath.IndexOf('?');
        if (queryIndex >= 0)
        {
            foreach (var pair in relativePath[(queryIndex + 1)..].Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = pair.Split('=', 2);
                if (parts.Length == 2 && UserTagFields.Contains(parts[0]))
                {
                    AddTag(tags, Uri.UnescapeDataString(parts[1]));
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(body))
        {
            try
            {
                using var document = JsonDocument.Parse(body);
                if (document.RootElement.ValueKind == JsonValueKind.Object)
                {
                    foreach (var property in document.RootElement.EnumerateObject())
                    {
                        if (UserTagFields.Contains(property.Name) && property.Value.ValueKind == JsonValueKind.String)
                        {
                            AddTag(tags, property.Value.GetString());
                        }
                    }
                }
            }
            catch (JsonException)
            {
                // 请求体格式异常由后端解析处理，标签提取失败不影响主流程。
            }
        }

        return tags;
    }

    /// <summary>读者基础信息响应携带的账号/条码号/用户 ID 也作为标签，使按卡号查询的缓存可按账号失效。</summary>
    private static IReadOnlyCollection<string> ExtractResponseTags(object? responseData)
    {
        var tags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (responseData is ReaderInfoDto info)
        {
            AddTag(tags, info.AccountId);
            AddTag(tags, info.UserBarcode);
            if (info.UserId.HasValue)
            {
                AddTag(tags, info.UserId.Value.ToString());
            }
        }

        return tags;
    }

    private static void AddTag(HashSet<string> tags, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            tags.Add(value.Trim());
        }
    }

    private async Task<LibspApiResponse<T>> SendCoreAsync<T>(
        HttpMethod method,
        string relativePath,
        object? payload,
        CancellationToken cancellationToken)
    {
        var requestUri = LibspApiEndpoints.BuildUri(_options, relativePath);
        // 使用运行时类型序列化，确保匿名对象/私有 record 也能按声明属性正确输出。
        var body = payload is null ? null : JsonSerializer.Serialize(payload, payload.GetType(), JsonOptions);

        // 最多尝试两次：首次使用当前 token；若返回 401 则刷新 token 后再试一次。
        for (var attempt = 0; attempt < 2; attempt++)
        {
            var accessToken = await tokenProvider.GetAccessTokenAsync(cancellationToken);

            using var request = new HttpRequestMessage(method, requestUri)
            {
                Content = body is null ? null : new StringContent(body, Encoding.UTF8, "application/json"),
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            request.Headers.TryAddWithoutValidation("X-Requested-With", "XMLHttpRequest");

            HttpResponseMessage response;
            try
            {
                response = await httpClient.SendAsync(request, cancellationToken);
            }
            catch (HttpRequestException ex)
            {
                throw new LibspApiException("请求 LSP 接口失败。", null, ex);
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                // 非调用方取消导致的 TaskCanceledException 通常是 HttpClient 超时。
                throw new LibspApiException("请求 LSP 接口超时。", null, ex);
            }

            using (response)
            {
                if (response.StatusCode == HttpStatusCode.Unauthorized && attempt == 0)
                {
                    // token 可能已失效：清空本地缓存，下一轮循环重新获取 token 后重试。
                    tokenProvider.Invalidate();
                    continue;
                }

                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
                return responseParser.Parse<T>(responseBody, (int)response.StatusCode);
            }
        }

        // 理论上第二轮循环必然返回或抛异常；仅在重试后仍为 401 时（不会走到这里）的兜底。
        throw new LibspApiException("LSP 接口认证失败。", 401);
    }
}
