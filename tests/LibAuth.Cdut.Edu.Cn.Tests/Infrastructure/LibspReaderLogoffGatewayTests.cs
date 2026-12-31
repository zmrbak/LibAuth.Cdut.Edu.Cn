using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using LibAuth.Cdut.Edu.Cn.Domain.Graduation;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Authentication;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Caching;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Configuration;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Http;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Readers;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Infrastructure;

/// <summary>LSP 离校注销网关测试（文档 6.3 POST /open/logoff2）。</summary>
public class LibspReaderLogoffGatewayTests
{
    private const string TokenJson = """
        {"access_token":"test-token","token_type":"bearer","expires_in":43199,"scope":"x","groupCode":"8888888888"}
        """;

    private static (LibspReaderLogoffGateway Gateway, StubHttpMessageHandler Handler) CreateGateway(
        Func<CapturedRequest, HttpResponseMessage> businessResponder)
    {
        var handler = new StubHttpMessageHandler(request =>
            request.Uri.Contains("/oauth/token")
                ? StubHttpMessageHandler.Json(TokenJson)
                : businessResponder(request));

        var httpClient = new HttpClient(handler);
        var options = Options.Create(new LibspOptions
        {
            BaseUrl = "https://open.libsp.cn",
            ClientId = "cid",
            ClientSecret = "secret",
        });
        var tokenProvider = new LibspTokenProvider(
            new LibspOAuthClient(httpClient, options, new LibspTokenResponseParser()),
            new LibspTokenStore());
        var apiClient = new LibspApiClient(
            httpClient,
            tokenProvider,
            options,
            new LibspApiResponseParser(),
            new LibspResponseCache(new MemoryCache(new MemoryCacheOptions()), options));
        return (new LibspReaderLogoffGateway(apiClient, tokenProvider), handler);
    }

    [Fact]
    public async Task LogoffAsync_ShouldUseLibCodeFromBasicInfoAndGroupCodeFromToken()
    {
        var (gateway, handler) = CreateGateway(_ => StubHttpMessageHandler.Json("""
            {"success":true,"message":"查询成功","errCode":8000,"data":{"retflag":"0","message":"02"}}
            """));

        var result = await gateway.LogoffAsync(
            "1", "142020209", "1234567890", TestContext.Current.CancellationToken);

        Assert.True(result.Success);
        Assert.Equal("02", result.Data!.Message);
        var request = handler.Requests[^1];
        Assert.Equal("POST", request.Method);
        Assert.Equal("https://open.libsp.cn/open/logoff2/", request.Uri);
        using var body = JsonDocument.Parse(request.Body);
        Assert.Equal("1", body.RootElement.GetProperty("redrflag").GetString());
        Assert.Equal("142020209", body.RootElement.GetProperty("primaryId").GetString());
        // libCode 来自 basicinfo 响应入参，groupCode 来自 /oauth/token 响应。
        Assert.Equal("1234567890", body.RootElement.GetProperty("libCode").GetString());
        Assert.Equal("8888888888", body.RootElement.GetProperty("groupCode").GetString());
    }

    [Fact]
    public async Task LogoffAsync_WhenCodesMissing_ShouldFallbackToDefault()
    {
        var handler = new StubHttpMessageHandler(request => request.Uri.Contains("/oauth/token")
            ? StubHttpMessageHandler.Json("""{"access_token":"test-token","expires_in":43199}""")
            : StubHttpMessageHandler.Json("""
                {"success":true,"message":"查询成功","errCode":8000,"data":{"retflag":"0","message":"02"}}
                """));
        var httpClient = new HttpClient(handler);
        var options = Options.Create(new LibspOptions { BaseUrl = "https://open.libsp.cn", ClientId = "cid", ClientSecret = "secret" });
        var tokenProvider = new LibspTokenProvider(
            new LibspOAuthClient(httpClient, options, new LibspTokenResponseParser()), new LibspTokenStore());
        var apiClient = new LibspApiClient(
            httpClient, tokenProvider, options, new LibspApiResponseParser(),
            new LibspResponseCache(new MemoryCache(new MemoryCacheOptions()), options));
        var gateway = new LibspReaderLogoffGateway(apiClient, tokenProvider);

        await gateway.LogoffAsync("1", "142020209", null, TestContext.Current.CancellationToken);

        using var body = JsonDocument.Parse(handler.Requests[^1].Body);
        Assert.Equal("0000000000", body.RootElement.GetProperty("libCode").GetString());
        Assert.Equal("0000000000", body.RootElement.GetProperty("groupCode").GetString());
    }

    [Theory]
    [InlineData("11", "读者信息不存在")]
    [InlineData("12", "读者已注销")]
    [InlineData("13", "读者有欠款未处理")]
    [InlineData("14", "读者有在借图书未还")]
    [InlineData("15", "注销参数不正确")]
    [InlineData("1314", "读者有欠款未处理且有在借图书未还")]
    public async Task LogoffAsync_WhenRetflagFailure_ShouldMapReason(string message, string expectedReason)
    {
        var json = JsonSerializer.Serialize(new
        {
            success = true,
            message = "查询成功",
            errCode = 8000,
            data = new { retflag = "1", message }
        });
        var (gateway, _) = CreateGateway(_ => StubHttpMessageHandler.Json(json));

        var result = await gateway.LogoffAsync(
            "1", "142020209", cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.Success);
        Assert.Equal("1", result.Data!.Retflag);
        Assert.Equal(message, result.Data.Message);
        Assert.Equal(expectedReason, ReaderLogoffRules
            .Interpret(result.Data.Retflag, result.Data.Message).FailureReason);
    }
}
