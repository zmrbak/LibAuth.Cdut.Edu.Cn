using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Http;

namespace LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Caching;

/// <summary>
/// 缓存条目：LSP 响应 + 该数据实际从 LSP 拉取的时刻（UTC）。
/// <para>命中缓存时原样返回 <see cref="FetchedAt"/>，使调用方可向用户展示数据新鲜度。</para>
/// </summary>
public sealed record LibspCachedResponse<T>(LibspApiResponse<T> Response, DateTimeOffset FetchedAt);
