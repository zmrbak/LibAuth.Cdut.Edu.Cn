using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using LibAuth.Cdut.Edu.Cn.Application.Readers;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Authentication;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Caching;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Configuration;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Http;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Readers;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Infrastructure;

/// <summary>LSP 读者扩展字段网关测试（文档 6.4 GET 查询 / 6.5 POST 修改）。</summary>
public class LibspReaderExtendFieldGatewayTests
{
    private const string TokenJson = """
        {"access_token":"test-token","token_type":"bearer","expires_in":43199,"scope":"x"}
        """;

    private static (LibspReaderExtendFieldGateway Gateway, StubHttpMessageHandler Handler) CreateGateway(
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
        return (new LibspReaderExtendFieldGateway(apiClient), handler);
    }

    [Fact]
    public async Task QueryAsync_SendsBearerGetAndMapsExtendFields()
    {
        var (gateway, handler) = CreateGateway(_ => StubHttpMessageHandler.Json("""
            {
              "success": true,
              "message": "操作成功",
              "errCode": 0,
              "data": {
                "data": [
                  {"id": 40, "name": "职业等级", "content": "A"},
                  {"id": 104, "name": "手机品牌", "content": ""}
                ],
                "totalCount": 2,
                "userId": 1
              }
            }
            """));

        var result = await gateway.QueryAsync("202510130308", TestContext.Current.CancellationToken);

        Assert.True(result.Success);
        Assert.Equal(0, result.ErrorCode);
        Assert.NotNull(result.Data);
        Assert.Equal(2, result.Data!.TotalCount);
        Assert.Equal(1, result.Data.UserId);
        Assert.Equal(2, result.Data.Items!.Count);
        Assert.Equal(40, result.Data.Items[0].Id);
        Assert.Equal("职业等级", result.Data.Items[0].Name);
        Assert.Equal("A", result.Data.Items[0].Content);
        Assert.Equal(104, result.Data.Items[1].Id);

        var request = handler.Requests[^1];
        Assert.Equal("GET", request.Method);
        Assert.Equal("https://open.libsp.cn/open/extendField/getExtendInfoByPrimaryId/?primaryId=202510130308", request.Uri);
        Assert.Equal("Bearer test-token", request.Headers["Authorization"]);
        Assert.Equal(string.Empty, request.Body);
    }

    [Fact]
    public async Task UpdateAsync_SendsBearerPostWithuserIdAndList()
    {
        var (gateway, handler) = CreateGateway(_ => StubHttpMessageHandler.Json("""
            {"success": true, "message": "操作成功", "errCode": 0, "data": null}
            """));

        var result = await gateway.UpdateAsync(
            1,
            [new ExtendFieldUpdateItem(40, "B"), new ExtendFieldUpdateItem(104, "apple")],
            TestContext.Current.CancellationToken);

        Assert.True(result.Success);
        Assert.Equal(0, result.ErrorCode);

        var request = handler.Requests[^1];
        Assert.Equal("POST", request.Method);
        Assert.Equal("https://open.libsp.cn/open/extendField/updateExtendInfoByPrimaryId", request.Uri);
        Assert.Equal("Bearer test-token", request.Headers["Authorization"]);
        Assert.Contains("application/json", request.Headers["Content-Type"]);

        using var body = JsonDocument.Parse(request.Body);
        Assert.Equal(1, body.RootElement.GetProperty("userId").GetInt32());
        var list = body.RootElement.GetProperty("list");
        Assert.Equal(2, list.GetArrayLength());
        Assert.Equal(40, list[0].GetProperty("extendFieldId").GetInt32());
        Assert.Equal("B", list[0].GetProperty("extendFieldContent").GetString());
        Assert.Equal(104, list[1].GetProperty("extendFieldId").GetInt32());
        Assert.Equal("apple", list[1].GetProperty("extendFieldContent").GetString());
    }

    [Fact]
    public async Task UpdateAsync_WhenMethodNotAllowed_ShouldFailWithStatusCodeWithoutRawUpstreamMessage()
    {
        var (gateway, _) = CreateGateway(_ => StubHttpMessageHandler.Json(
            """{"timestamp":1798616854721,"status":405,"error":"Method Not Allowed","message":"No message available","path":"/open/extendField/updateExtendInfoByPrimaryId"}""",
            HttpStatusCode.MethodNotAllowed));

        var result = await gateway.UpdateAsync(
            1, [new ExtendFieldUpdateItem(199, "2026-12-30 16:22:18，自动注销(正常)")],
            TestContext.Current.CancellationToken);

        Assert.False(result.Success);
        Assert.Equal(405, result.ErrorCode);
        Assert.Contains("405", result.Message);
        Assert.DoesNotContain("No message available", result.Message);
    }

    [Fact]
    public async Task QueryAsync_WhenUnauthorized_RefreshesTokenAndRetries()
    {
        var businessCalls = 0;
        var (gateway, handler) = CreateGateway(_ =>
        {
            businessCalls++;
            return businessCalls == 1
                ? StubHttpMessageHandler.Json("{}", HttpStatusCode.Unauthorized)
                : StubHttpMessageHandler.Json("""
                    {"success":true,"errCode":0,"message":"ok","data":{"data":[],"totalCount":0,"userId":1}}
                    """);
        });

        var result = await gateway.QueryAsync("admin", TestContext.Current.CancellationToken);

        Assert.True(result.Success);
        Assert.Equal(2, businessCalls);
        Assert.Equal(2, handler.Requests.Count(r => r.Uri.Contains("/oauth/token")));
    }
}
