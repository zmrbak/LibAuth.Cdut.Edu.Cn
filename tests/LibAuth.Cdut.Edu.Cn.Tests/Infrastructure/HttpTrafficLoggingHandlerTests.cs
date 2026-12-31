using System.Net;
using System.Text;
using Microsoft.Extensions.Logging;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Http;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Infrastructure;

public class HttpTrafficLoggingHandlerTests
{
    [Fact]
    public async Task SendAsync_ShouldLogOnlyResponseWithoutConsumingBody()
    {
        var logger = new CapturingLogger();
        var stub = new StubHttpMessageHandler(_ => StubHttpMessageHandler.Json(
            """{"success":true,"message":"ok"}""", HttpStatusCode.OK));
        using var httpClient = new HttpClient(
            new HttpTrafficLoggingHandler(logger) { InnerHandler = stub });

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://example.test/open/api?primaryId=2021010085")
        {
            Content = new StringContent("""{"userId":1}""", Encoding.UTF8, "application/json")
        };
        request.Headers.TryAddWithoutValidation("Authorization", "Bearer secret-token");

        using var response = await httpClient.SendAsync(request, CancellationToken.None);
        var downstreamBody = await response.Content.ReadAsStringAsync(CancellationToken.None);

        Assert.Equal("""{"success":true,"message":"ok"}""", downstreamBody);
        var message = Assert.Single(logger.Messages);
        Assert.Contains("HTTP 出站响应", message);
        Assert.Contains("POST", message);
        Assert.Contains("https://example.test/open/api?primaryId=2021010085", message);
        Assert.Contains("200 OK", message);
        Assert.Contains("""{"success":true,"message":"ok"}""", message);
        Assert.DoesNotContain("响应头", message);
        Assert.DoesNotContain("HTTP 出站请求", message);
    }

    private sealed class CapturingLogger : ILogger<HttpTrafficLoggingHandler>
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
