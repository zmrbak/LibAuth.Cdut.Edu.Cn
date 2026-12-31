using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using LibAuth.Cdut.Edu.Cn.Application.Readers;
using LibAuth.Cdut.Edu.Cn.Domain.Graduation;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Thesis;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Thesis.Configuration;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Thesis.Http;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Infrastructure;

/// <summary>论文系统 HTTP 客户端与离校论文状态映射测试。</summary>
public class ThesisSubmissionGatewayTests
{
    private static ThesisInfoGateway CreateGateway(
        Func<CapturedRequest, HttpResponseMessage> responder,
        out StubHttpMessageHandler handler)
    {
        handler = new StubHttpMessageHandler(responder);
        var client = new ThesisApiClient(
            new HttpClient(handler),
            Options.Create(new ThesisOptions { BaseUrl = "https://192.168.250.135" }),
            NullLogger<ThesisApiClient>.Instance);
        return new ThesisInfoGateway(client);
    }

    [Theory]
    [InlineData("已审核", true)]
    [InlineData("已提交未审核", false)]
    [InlineData("未提交", false)]
    [InlineData("无人", false)]
    [InlineData("无上传论文权限", false)]
    [InlineData("未知状态", false)]
    [InlineData(null, false)]
    public void IsApproved_ShouldAcceptOnlyApprovedStatus(string? status, bool expected)
        => Assert.Equal(expected, ThesisStatus.IsApproved(status));

    [Fact]
    public async Task QueryAsync_ShouldRequestStudentInfoEndpointAndParseResponse()
    {
        var gateway = CreateGateway(_ => StubHttpMessageHandler.Json(
            """{"pstuNumber":"10201401498","success":true,"paperSubmitStatus":"未提交","pstuZhName":"赵庆明"}"""),
            out var handler);

        var info = await gateway.QueryAsync("10201401498", CancellationToken.None);

        Assert.NotNull(info);
        Assert.Equal("10201401498", info.PstuNumber);
        Assert.True(info.Success);
        Assert.Equal(ThesisStatus.NotSubmitted, info.PaperSubmitStatus);
        Assert.Equal("赵庆明", info.PstuZhName);
        var request = Assert.Single(handler.Requests);
        Assert.Equal("GET", request.Method);
        Assert.Equal("https://192.168.250.135/api/studentInfo.htm?pstuNumber=10201401498", request.Uri);
    }

    [Fact]
    public async Task QueryAsync_ShouldHtmlDecodeEchoedFields()
    {
        // 论文系统会把 / 编码为 &#x2F; 回显，解码后应与原始学工号一致。
        var gateway = CreateGateway(_ => StubHttpMessageHandler.Json(
            """{"pstuNumber":"JS001&#x2F;*","success":true,"paperSubmitStatus":"无人","pstuZhName":""}"""),
            out _);

        var info = await gateway.QueryAsync("JS001/*", CancellationToken.None);

        Assert.NotNull(info);
        Assert.Equal("JS001/*", info.PstuNumber);
        Assert.Equal(ThesisStatus.NoRecord, info.PaperSubmitStatus);
        Assert.Equal(string.Empty, info.PstuZhName);
    }

    [Theory]
    [InlineData(200, """{"pstuNumber":"20181316014","success":false,"paperSubmitStatus":"","pstuZhName":""}""")]
    [InlineData(412, "")]
    [InlineData(200, "not-json")]
    public async Task QueryAsync_WhenUnavailable_ShouldReturnNull(int httpStatus, string body)
    {
        var gateway = CreateGateway(
            _ => StubHttpMessageHandler.Json(body, (HttpStatusCode)httpStatus),
            out _);

        Assert.Null(await gateway.QueryAsync("20181316014", CancellationToken.None));
    }

    [Fact]
    public async Task QueryAsync_WhenNetworkError_ShouldReturnNull()
    {
        var gateway = CreateGateway(_ => throw new HttpRequestException("连接失败"), out _);

        Assert.Null(await gateway.QueryAsync("20181316014", CancellationToken.None));
    }

    [Fact]
    public async Task GetSubmissionAsync_ShouldReturnFullThesisInfo()
    {
        var infoGateway = CreateGateway(_ => StubHttpMessageHandler.Json(
            """{"pstuNumber":"2020010065","success":true,"paperSubmitStatus":"已审核","pstuZhName":"龚丁"}"""),
            out _);
        var submissionGateway = new ThesisSubmissionGateway(infoGateway);

        var submission = await submissionGateway.GetSubmissionAsync("2020010065", CancellationToken.None);

        Assert.NotNull(submission);
        Assert.Equal(ThesisStatus.Approved, submission.PaperSubmitStatus);
        Assert.Equal("2020010065", submission.PstuNumber);
        Assert.Equal("龚丁", submission.PstuZhName);
        Assert.True(submission.IsApproved);
    }

    [Fact]
    public async Task GetSubmissionAsync_WhenQueryFails_ShouldReturnNull()
    {
        var infoGateway = CreateGateway(_ => throw new HttpRequestException("连接失败"), out _);
        var submissionGateway = new ThesisSubmissionGateway(infoGateway);

        Assert.Null(await submissionGateway.GetSubmissionAsync("2020010065", CancellationToken.None));
    }
}
