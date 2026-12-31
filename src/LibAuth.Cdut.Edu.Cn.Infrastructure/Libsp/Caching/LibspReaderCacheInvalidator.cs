using LibAuth.Cdut.Edu.Cn.Application.Readers;

namespace LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Caching;

/// <summary>
/// <see cref="IReaderCacheInvalidator"/> 实现：按用户标签失效 LSP 响应缓存。
/// </summary>
public sealed class LibspReaderCacheInvalidator(LibspResponseCache responseCache) : IReaderCacheInvalidator
{
    public void Invalidate(string userKey) => responseCache.InvalidateByTag(userKey);
}
