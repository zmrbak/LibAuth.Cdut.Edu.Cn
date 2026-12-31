namespace LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Authentication;

/// <summary>
/// 线程安全的 LSP access_token 内存存储。
/// <para>
/// 以绝对过期时间判断令牌是否可用，并预留 30 秒安全提前量，
/// 避免在令牌即将失效时发出请求导致 401。
/// </para>
/// </summary>
public sealed class LibspTokenStore
{
    /// <summary>提前视为过期的安全时间窗口。</summary>
    private static readonly TimeSpan ExpirySafetyMargin = TimeSpan.FromSeconds(30);

    private readonly object _sync = new();
    private LibspToken? _token;

    /// <summary>尝试获取仍在有效期内的完整令牌（含机构代码）。</summary>
    public bool TryGetValidTokenDetail(out LibspToken? token)
    {
        lock (_sync)
        {
            if (_token is not null &&
                !string.IsNullOrWhiteSpace(_token.AccessToken) &&
                _token.ExpiresAtUtc > DateTimeOffset.UtcNow.Add(ExpirySafetyMargin))
            {
                token = _token;
                return true;
            }

            token = null;
            return false;
        }
    }

    /// <summary>尝试获取仍在有效期内的令牌。</summary>
    public bool TryGetValidToken(out string accessToken)
    {
        var ok = TryGetValidTokenDetail(out var token);
        accessToken = ok ? token!.AccessToken : string.Empty;
        return ok;
    }

    /// <summary>保存新获取的令牌。</summary>
    public void Store(LibspToken token)
    {
        lock (_sync)
        {
            _token = token;
        }
    }

    /// <summary>清除缓存令牌（收到上游 401 时使用）。</summary>
    public void Clear()
    {
        lock (_sync)
        {
            _token = null;
        }
    }
}
