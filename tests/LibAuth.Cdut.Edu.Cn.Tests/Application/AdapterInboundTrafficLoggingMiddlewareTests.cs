using System.Text;
using Graduate.Leave.Adapter.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Application;

/// <summary>Adapter 入站流量日志中间件：打印请求参数与响应体、保持响应可读、非目标路径跳过。</summary>
public class AdapterInboundTrafficLoggingMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_OnTargetPath_ShouldLogRequestAndResponseAndKeepBodyReadable()
    {
        var logger = new CapturingLogger<InboundTrafficLoggingMiddleware>();
        var middleware = new InboundTrafficLoggingMiddleware(
            async ctx =>
            {
                ctx.Response.StatusCode = 200;
                ctx.Response.ContentType = "application/json; charset=utf-8";
                await ctx.Response.WriteAsync("""{"result":"连接正常"}""", ctx.RequestAborted);
            },
            logger);

        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = "/GetLibUsersLX.asmx/GetUserInFoLX";
        context.Request.QueryString = new QueryString("?n1=2021010085&n2=WangYan&n3=key&n4=1");
        context.Request.Headers["X-Real-IP"] = "202.115.133.160";
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        context.Response.Body.Position = 0;
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync(TestContext.Current.CancellationToken);
        Assert.Equal("""{"result":"连接正常"}""", body);

        Assert.Equal(2, logger.Messages.Count);
        var reqLog = logger.Messages[0];
        Assert.Contains("HTTP 入站请求 >>> GET /GetLibUsersLX.asmx/GetUserInFoLX", reqLog);
        Assert.Contains("参数：?n1=2021010085&n2=WangYan&n3=key&n4=1", reqLog);
        Assert.Contains("X-Real-IP: 202.115.133.160", reqLog);

        var respLog = logger.Messages[1];
        Assert.Contains("HTTP 入站响应 <<< GET /GetLibUsersLX.asmx/GetUserInFoLX | 200", respLog);
        Assert.Contains("""响应体：{"result":"连接正常"}""", respLog);
    }

    [Fact]
    public async Task InvokeAsync_OnOtherPath_ShouldSkipLogging()
    {
        var logger = new CapturingLogger<InboundTrafficLoggingMiddleware>();
        var nextCalled = false;
        var middleware = new InboundTrafficLoggingMiddleware(
            _ => { nextCalled = true; return Task.CompletedTask; }, logger);

        var context = new DefaultHttpContext();
        context.Request.Path = "/health";

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled);
        Assert.Empty(logger.Messages);
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
            => Messages.Add(formatter(state, exception));
    }
}
