namespace LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Authentication;

/// <summary>
/// LSP OAuth access_token、机构代码及其过期时间。
/// </summary>
/// <param name="AccessToken">访问令牌。</param>
/// <param name="ExpiresAtUtc">令牌过期时间（UTC）。</param>
/// <param name="GroupCode">机构代码（来自 /oauth/token 响应，供 /open/logoff2 使用）。</param>
public sealed record LibspToken(
    string AccessToken,
    DateTimeOffset ExpiresAtUtc,
    string? GroupCode = null);
