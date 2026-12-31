using Microsoft.Extensions.Logging;

namespace LibAuth.Cdut.Edu.Cn.Infrastructure.Http;

/// <summary>
/// 出站 HTTP 响应日志处理器：原样打印响应的方法、URI、状态码与响应体。
/// <para>挂载在所有出站 <see cref="HttpClient"/> 上（LSP OAuth 与业务接口、论文系统），便于本地联调排查上游问题；
/// 读取响应体前先缓冲，保证下游处理器仍可正常读取。</para>
/// </summary>
public sealed class HttpTrafficLoggingHandler(ILogger<HttpTrafficLoggingHandler> logger) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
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
}
