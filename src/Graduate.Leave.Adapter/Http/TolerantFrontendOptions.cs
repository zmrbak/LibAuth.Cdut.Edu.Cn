using System.Net;
using System.Net.Sockets;

namespace Graduate.Leave.Adapter.Http;

/// <summary>容错前置代理的对外端点与内部 Kestrel 回环端点。</summary>
public sealed record TolerantFrontendOptions(IPEndPoint Public, IPEndPoint Internal)
{
    /// <summary>
    /// 从配置解析对外 HTTP 监听端点，并分配一个空闲的内部回环端口供 Kestrel 使用。
    /// 仅当首个监听地址为明文 HTTP 时启用（HTTPS 场景由 Nginx 终止 TLS，不适用本代理）。
    /// </summary>
    public static TolerantFrontendOptions? Resolve(IConfiguration configuration)
    {
        var urls = configuration["urls"];
        if (string.IsNullOrWhiteSpace(urls)) return null;

        var firstHttp = urls
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault(u => u.StartsWith("http://", StringComparison.OrdinalIgnoreCase));
        var publicEndpoint = ListenAddressParser.ParseFirst(firstHttp);
        if (publicEndpoint is null) return null;

        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var internalPort = ((IPEndPoint)probe.LocalEndpoint).Port;
        return new TolerantFrontendOptions(publicEndpoint, new IPEndPoint(IPAddress.Loopback, internalPort));
    }
}
