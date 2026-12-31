using LibAuth.Cdut.Edu.Cn.Application.Security;
using Microsoft.Extensions.Options;

namespace LibAuth.Cdut.Edu.Cn.Api.Security;

/// <summary>
/// 解析请求的真实来源 IP，具体实现见 <see cref="ClientIpExtractor"/>。
/// <para>
/// 部署于 Nginx 后时按 <c>X-Real-IP</c> → <c>REMOTE-HOST</c> → <c>X-Forwarded-For</c>（末项）顺序取值，
/// 否则回退到 <c>Connection.RemoteIpAddress</c>。
/// </para>
/// </summary>
public sealed class ClientIpResolver(IOptions<IpWhitelistOptions> options)
{
    private readonly IpWhitelistOptions _options = options.Value;

    public string? Resolve(HttpContext context)
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var header in context.Request.Headers)
        {
            headers[header.Key] = header.Value.ToString();
        }

        return ClientIpExtractor.Extract(
            context.Connection.RemoteIpAddress?.ToString(),
            headers,
            _options.TrustForwardedHeaders,
            _options.TrustedForwardedHeaders);
    }
}
