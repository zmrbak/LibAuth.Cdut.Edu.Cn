using System.Net;
using System.Text;
using Graduate.Leave.Adapter.Http;
using Microsoft.Extensions.Logging;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Application;

/// <summary>Adapter 出站流量日志处理器：请求与响应都打印、且不影响下游读取消息体。</summary>
public class AdapterHttpTrafficLoggingHandlerTests
{
    [Fact]
    public async Task SendAsync_ShouldLogBothRequestAndResponseAndKeepBodyReadable()
    {
        var logger = new CapturingLogger<HttpTrafficLoggingHandler>();
        using var handler = new HttpTrafficLoggingHandler(logger)
        {
            InnerHandler = new StubHandler("""{"code":0,"msg":"正常"}""")
        };
        using var client = new HttpClient(handler);

        using var request = new HttpRequestMessage(HttpMethod.Post, "http://192.168.250.245/Graduation")
        {
            Content = new StringContent("""{"readerId":"2021010085"}""", Encoding.UTF8, "application/json")
        };
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Equal("""{"code":0,"msg":"正常"}""", body);

        Assert.Equal(2, logger.Messages.Count);
        var reqLog = logger.Messages[0];
        Assert.Contains("HTTP 出站请求 >>> POST http://192.168.250.245/Graduation", reqLog);
        Assert.DoesNotContain("请求头", reqLog);
        Assert.Contains("""请求体：{"readerId":"2021010085"}""", reqLog);

        var respLog = logger.Messages[1];
        Assert.Contains("HTTP 出站响应 <<< POST http://192.168.250.245/Graduation | 200 OK", respLog);
        Assert.Contains("""响应体：{"code":0,"msg":"正常"}""", respLog);
        Assert.DoesNotContain("响应头", respLog);
    }

    private sealed class StubHandler(string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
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
