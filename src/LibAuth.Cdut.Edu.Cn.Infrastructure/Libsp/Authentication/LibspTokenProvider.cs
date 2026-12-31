namespace LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Authentication;

/// <summary>
/// 提供有效 LSP access_token 的组件。
/// <para>
/// 先读 <see cref="LibspTokenStore"/> 缓存；缓存失效时通过信号量串行刷新，
/// 避免高并发下同时请求 OAuth 接口。401 场景由 <c>LibspApiClient</c> 调用
/// <see cref="Invalidate"/> 清除缓存后重试。
/// </para>
/// </summary>
public sealed class LibspTokenProvider(LibspOAuthClient oauthClient, LibspTokenStore tokenStore)
{
    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    /// <summary>
    /// 获取有效的 access_token；如缓存不可用则向 LSP 重新申请。
    /// </summary>
    public async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default)
        => (await GetTokenAsync(cancellationToken)).AccessToken;

    /// <summary>
    /// 获取当前有效令牌（含机构代码）；如缓存不可用则向 LSP 重新申请。
    /// </summary>
    public async Task<LibspToken> GetTokenAsync(CancellationToken cancellationToken = default)
    {
        // 无锁快路径：大多数请求直接命中有效 token，不进入信号量排队。
        if (tokenStore.TryGetValidTokenDetail(out var cached))
        {
            return cached!;
        }

        await _refreshLock.WaitAsync(cancellationToken);
        try
        {
            // 双重检查：可能在等待锁期间已有其他请求完成刷新。
            if (tokenStore.TryGetValidTokenDetail(out cached))
            {
                return cached!;
            }

            var refreshedToken = await oauthClient.GetTokenAsync(cancellationToken);
            tokenStore.Store(refreshedToken);
            return refreshedToken;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    /// <summary>获取机构代码（来自 /oauth/token 响应的 groupCode），供 /open/logoff2 使用。</summary>
    public async Task<string?> GetGroupCodeAsync(CancellationToken cancellationToken = default)
        => (await GetTokenAsync(cancellationToken)).GroupCode;

    /// <summary>强制清除当前缓存令牌。</summary>
    public void Invalidate() => tokenStore.Clear();
}
