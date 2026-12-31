using System.Net.Http.Headers;
using Microsoft.Extensions.Logging;

namespace Graduate.Leave.Adapter.Http;

/// <summary>
/// 出站 HTTP 流量日志处理器：原样打印发往其它服务器的请求内容（方法/URI/请求头/请求体）
/// 以及被请求方返回的响应内容（状态码/响应体）。
/// <para>读取消息体前先缓冲，保证下游处理器仍可正常读取。</para>
/// </summary>
public sealed class HttpTrafficLoggingHandler(ILogger<HttpTrafficLoggingHandler> logger) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var requestBody = await ReadBodyAsync(request.Content, cancellationToken);
        logger.LogInformation(
            "HTTP 出站请求 >>> {Method} {Uri}\n请求头：{Headers}\n请求体：{Body}",
            request.Method,
            request.RequestUri,
            FormatHeaders(request.Headers, request.Content?.Headers),
            requestBody);

        var response = await base.SendAsync(request, cancellationToken);
        var responseBody = await ReadBodyAsync(response.Content, cancellationToken);
        logger.LogInformation(
            "HTTP 出站响应 <<< {Method} {Uri} | {StatusCode} {ReasonPhrase}\n响应体：{Body}",
            request.Method,
            request.RequestUri,
            (int)response.StatusCode,
            response.ReasonPhrase,
            responseBody);

        return response;
    }

    private static async Task<string> ReadBodyAsync(HttpContent? content, CancellationToken cancellationToken)
    {
        if (content is null || content.Headers.ContentLength == 0)
        {
            return string.Empty;
        }

        await content.LoadIntoBufferAsync(cancellationToken);
        return await content.ReadAsStringAsync(cancellationToken);
    }

    private static string FormatHeaders(
        HttpRequestHeaders requestHeaders,
        HttpContentHeaders? contentHeaders)
    {
        var lines = requestHeaders
            .Select(header => $"{header.Key}: {string.Join(", ", header.Value)}")
            .ToList();
        if (contentHeaders is not null)
        {
            lines.AddRange(contentHeaders.Select(header => $"{header.Key}: {string.Join(", ", header.Value)}"));
        }

        return lines.Count == 0 ? "(无)" : string.Join(Environment.NewLine, lines);
    }
}
