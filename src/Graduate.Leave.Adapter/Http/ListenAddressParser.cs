using System.Net;

namespace Graduate.Leave.Adapter.Http;

/// <summary>从 ASP.NET Core 的 <c>Urls</c>  / <c>ASPNETCORE_URLS</c> 配置中解析首个监听端点。</summary>
public static class ListenAddressParser
{
    public static IPEndPoint? ParseFirst(string? urls)
    {
        if (string.IsNullOrWhiteSpace(urls)) return null;

        foreach (var raw in urls.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            // Uri 不接受 * / + 通配符主机名，先替换为 0.0.0.0。
            var normalized = raw.Replace("://*:", "://0.0.0.0:").Replace("://+:", "://0.0.0.0:");
            if (!Uri.TryCreate(normalized, UriKind.Absolute, out var uri)) continue;

            var port = uri.Port > 0 ? uri.Port : (uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase) ? 443 : 80);
            IPAddress address;
            if (uri.Host is "*" or "+" or "0.0.0.0")
            {
                address = IPAddress.Any;
            }
            else if (uri.Host == "[::]" || uri.Host == "::")
            {
                address = IPAddress.IPv6Any;
            }
            else if (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase))
            {
                address = IPAddress.Loopback;
            }
            else if (!IPAddress.TryParse(uri.Host, out address!))
            {
                continue;
            }

            return new IPEndPoint(address, port);
        }

        return null;
    }
}
