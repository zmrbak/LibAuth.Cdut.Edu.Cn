using LibAuth.Cdut.Edu.Cn.Domain.Security;

namespace LibAuth.Cdut.Edu.Cn.Application.Security;

/// <summary>
/// 从反向代理转发头中提取真实客户端 IP（不依赖 HttpContext，便于单元测试）。
/// <para>
/// 针对本项目的 Nginx 配置：
/// <list type="bullet">
///   <item><description><c>X-Real-IP</c> / <c>REMOTE-HOST</c> = <c>$remote_addr</c>，由 Nginx 直接覆盖，不可被客户端伪造，优先采用；</description></item>
///   <item><description><c>X-Forwarded-For</c> = <c>$proxy_add_x_forwarded_for</c>，格式为「客户端传入值, ..., $remote_addr」，
///   客户端可伪造首项，故取最右侧由 Nginx 追加的地址。</description></item>
/// </list>
/// 未启用转发头信任或所有头均无效时回退到直连地址 <c>RemoteIpAddress</c>。
/// </para>
/// </summary>
public static class ClientIpExtractor
{
    public const string XForwardedForHeader = "X-Forwarded-For";

    /// <summary>
    /// 提取真实客户端 IP。
    /// </summary>
    /// <param name="remoteIpAddress">TCP 直连地址（<c>HttpContext.Connection.RemoteIpAddress</c>）。</param>
    /// <param name="headers">请求头字典（键大小写不敏感）。</param>
    /// <param name="trustForwardedHeaders">是否信任转发头。</param>
    /// <param name="trustedHeaders">按优先级排列的转发头名称；为 null 时使用默认顺序。</param>
    public static string? Extract(
        string? remoteIpAddress,
        IReadOnlyDictionary<string, string> headers,
        bool trustForwardedHeaders,
        IEnumerable<string>? trustedHeaders = null)
    {
        if (trustForwardedHeaders)
        {
            foreach (var headerName in trustedHeaders ?? IpWhitelistOptions.DefaultTrustedForwardedHeaders)
            {
                if (!headers.TryGetValue(headerName, out var raw) || string.IsNullOrWhiteSpace(raw))
                {
                    continue;
                }

                if (ExtractFromHeader(headerName, raw) is { } extracted)
                {
                    return extracted;
                }
            }
        }

        return Normalize(remoteIpAddress);
    }

    /// <summary>归一化 IP 文本：剥离端口，并将 IPv4 映射的 IPv6 转为 IPv4。</summary>
    public static string? Normalize(string? candidate)
    {
        if (string.IsNullOrWhiteSpace(candidate))
        {
            return null;
        }

        var value = candidate.Trim();
        // 处理可能携带端口的写法，如 1.2.3.4:5678 或 [::1]:5678。
        if (value.StartsWith('['))
        {
            var closing = value.IndexOf(']');
            if (closing > 0)
            {
                value = value[1..closing];
            }
        }
        else if (value.Contains(':'))
        {
            var lastColon = value.LastIndexOf(':');
            if (!value[..lastColon].Contains(':'))
            {
                value = value[..lastColon];
            }
        }

        return IpAddressRule.TryNormalize(value, out var address) ? address!.ToString() : null;
    }

    private static string? ExtractFromHeader(string headerName, string raw)
    {
        if (headerName.Equals(XForwardedForHeader, StringComparison.OrdinalIgnoreCase))
        {
            // $proxy_add_x_forwarded_for 将 $remote_addr 追加在最右侧，取末尾以避免首项伪造。
            var entries = raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            for (var i = entries.Length - 1; i >= 0; i--)
            {
                if (Normalize(entries[i]) is { } ip)
                {
                    return ip;
                }
            }

            return null;
        }

        return Normalize(raw);
    }
}
