using Microsoft.Extensions.Logging;

namespace Graduate.Leave.Adapter.Http;

/// <summary>
/// 入站流量日志中间件：打印发往 <c>/GetLibUsersLX.asmx</c> 的请求参数与响应内容。
/// <para>放在管道最外层，确保 [IpWhitelist] 拒绝的响应也能记录；缓冲响应体后写回，不影响下游读取。</para>
/// </summary>
public sealed class InboundTrafficLoggingMiddleware(
    RequestDelegate next,
    ILogger<InboundTrafficLoggingMiddleware> logger)
{
    private const string TargetPath = "/GetLibUsersLX.asmx";

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments(TargetPath, StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }

        var request = context.Request;
        logger.LogInformation(
            "HTTP 入站请求 >>> {Method} {Path}\n参数：{Query}\n请求头：{Headers}",
            request.Method,
            request.Path,
            request.QueryString.Value ?? string.Empty,
            FormatHeaders(request.Headers));

        var originalBody = context.Response.Body;
        using var buffer = new MemoryStream();
        context.Response.Body = buffer;
        try
        {
            await next(context);
        }
        finally
        {
            context.Response.Body = originalBody;
        }

        buffer.Position = 0;
        var responseBody = await new StreamReader(buffer).ReadToEndAsync(context.RequestAborted);
        buffer.Position = 0;
        await buffer.CopyToAsync(originalBody, context.RequestAborted);

        logger.LogInformation(
            "HTTP 入站响应 <<< {Method} {Path} | {StatusCode}\n响应体：{Body}",
            request.Method,
            request.Path,
            context.Response.StatusCode,
            responseBody);
    }

    private static string FormatHeaders(IHeaderDictionary headers)
    {
        var lines = headers
            .Select(header => $"{header.Key}: {header.Value}")
            .ToList();
        return lines.Count == 0 ? "(无)" : string.Join(Environment.NewLine, lines);
    }
}
