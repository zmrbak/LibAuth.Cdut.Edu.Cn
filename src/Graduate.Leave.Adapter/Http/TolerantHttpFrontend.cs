using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Logging;

namespace Graduate.Leave.Adapter.Http;

/// <summary>
/// 前置容错 TCP 代理：监听对外端口，把 HTTP 请求行中裸 UTF-8 字节 percent-encode 后转发给内部 Kestrel，
/// 并把响应原样回传客户端。
/// <para>
/// 仅处理明文 HTTP/1.x（部署在 Nginx 后，TLS 由 Nginx 终止）。
/// 其余字节（请求头、请求体、响应）双向透传，不影响 ASP.NET Core 的中间件、白名单与日志。
/// </para>
/// </summary>
public sealed class TolerantHttpFrontend(
    IPEndPoint publicEndpoint,
    IPEndPoint internalEndpoint,
    ILogger<TolerantHttpFrontend> logger)
{
    private const int BufferSize = 8192;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        using var listener = new TcpListener(publicEndpoint);
        listener.Start();
        logger.LogInformation(
            "容错前置代理已启动：{Public} -> {Internal}（自动编码请求行中的裸 UTF-8 字节）",
            publicEndpoint, internalEndpoint);

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                TcpClient client;
                try
                {
                    client = await listener.AcceptTcpClientAsync(cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (SocketException ex) when (ex.SocketErrorCode == SocketError.Interrupted)
                {
                    break;
                }

                _ = Task.Run(() => HandleClientAsync(client, cancellationToken), cancellationToken);
            }
        }
        finally
        {
            listener.Stop();
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken cancellationToken)
    {
        try
        {
            using (client)
            using (var upstream = new TcpClient())
            {
                await upstream.ConnectAsync(internalEndpoint, cancellationToken);
                var inbound = client.GetStream();
                var outbound = upstream.GetStream();

                var requestLine = await RawRequestLineSanitizer.ReadRequestLineAsync(inbound, cancellationToken);
                if (requestLine.Length == 0) return;

                var sanitized = RawRequestLineSanitizer.SanitizeRequestLine(requestLine);
                await outbound.WriteAsync(sanitized, cancellationToken);
                await outbound.FlushAsync(cancellationToken);

                var clientToUpstream = PumpAsync(inbound, outbound, cancellationToken);
                var upstreamToClient = PumpAsync(outbound, inbound, cancellationToken);
                await Task.WhenAll(clientToUpstream, upstreamToClient);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "容错前置代理转发失败：{Endpoint}", publicEndpoint);
        }
    }

    private static async Task PumpAsync(Stream source, Stream destination, CancellationToken cancellationToken)
    {
        var buffer = new byte[BufferSize];
        try
        {
            while (true)
            {
                var read = await source.ReadAsync(buffer, cancellationToken);
                if (read == 0) break;
                await destination.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                await destination.FlushAsync(cancellationToken);
            }
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or SocketException)
        {
            // 对端关闭连接属正常情况。
        }
    }
}
