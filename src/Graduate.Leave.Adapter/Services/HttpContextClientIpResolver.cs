using System.Net;
using System.Net.Sockets;

namespace Graduate.Leave.Adapter.Services;

/// <summary>
/// 从 HTTP 上下文解析真实客户端 IP（面向 nginx 反向代理场景）。
/// <para>
/// 优先级：X-Real-IP &gt; X-Forwarded-For（首段）&gt; X-Original-For &gt; RemoteIpAddress。
/// nginx 通常用 <c>proxy_set_header X-Real-IP $remote_addr;</c> 覆盖该头，故最可信；
/// 解析时统一剥离端口、处理逗号分隔列表与 IPv4-mapped IPv6，避免 IPv6 被误截断。
/// </para>
/// </summary>
public sealed class HttpContextClientIpResolver(IHttpContextAccessor accessor) : IClientIpResolver
{
    private static readonly string[] ForwardedHeaders = ["X-Real-IP", "X-Forwarded-For", "X-Original-For"];

    public string Resolve()
    {
        var context = accessor.HttpContext;
        if (context is null) return "0.0.0.0";

        foreach (var header in ForwardedHeaders)
        {
            if (!context.Request.Headers.TryGetValue(header, out var values)) continue;

            foreach (var value in values)
            {
                var ip = NormalizeIp(value);
                if (ip.Length > 0) return ip;
            }
        }

        var remote = NormalizeIp(context.Connection.RemoteIpAddress?.ToString());
        return remote.Length > 0 ? remote : "0.0.0.0";
    }

    /// <summary>规范化代理头或地址中的 IP：取首段、剥离端口、还原 IPv4-mapped IPv6。</summary>
    internal static string NormalizeIp(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var text = value.Trim();

        // X-Forwarded-For: "client, proxy1, proxy2" 取最左侧客户端。
        var comma = text.IndexOf(',');
        if (comma >= 0) text = text[..comma].Trim();

        // [IPv6]:port 形式。
        if (text.StartsWith('['))
        {
            var close = text.IndexOf(']');
            if (close >= 0) return text[1..close];
        }

        // IPv4:port 形式（仅单个冒号且后段为数字）。
        var colon = text.IndexOf(':');
        if (colon >= 0 && colon == text.LastIndexOf(':') &&
            int.TryParse(text[(colon + 1)..], out _))
        {
            text = text[..colon];
        }

        // IPv4-mapped IPv6（::ffff:192.168.1.1）还原为 IPv4，便于与白名单比对。
        if (text.StartsWith("::ffff:", StringComparison.OrdinalIgnoreCase))
        {
            var mapped = text["::ffff:".Length..];
            if (IPAddress.TryParse(mapped, out var parsed) && parsed.AddressFamily == AddressFamily.InterNetwork)
            {
                return mapped;
            }
        }

        return text;
    }
}
