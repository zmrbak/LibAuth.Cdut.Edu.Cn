using System.Net;
using System.Text;
using System.Text.Json;
using Graduate.Leave.Adapter.Configuration;
using Graduate.Leave.Adapter.Models;
using Graduate.Leave.Adapter.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Application;

public class LeaveAdapterServiceTests
{
    private const string ApiKey = "202112userInFoLX_Key";

    private static readonly LeaveAdapterOptions AdapterOptions = new()
    {
        GraduationBaseUrl = "http://192.168.250.245",
        ApiKey = ApiKey
    };

    private static LeaveAdapterService CreateService(StubGraduationDownstream? downstream = null)
        => new(downstream ?? new StubGraduationDownstream(),
            new AdapterRequestValidator(Options.Create(AdapterOptions)));

    [Theory]
    [InlineData("2021010085", "王岩", "wrong-key", "1")]
    [InlineData("2021010085", "王岩", ApiKey, "3")]
    [InlineData("2021010085", "王岩", ApiKey, "")]
    public async Task Handle_WhenKeyOrLeaveModeInvalid_ShouldReturnParamError(string n1, string n2, string n3, string n4)
    {
        var downstream = new StubGraduationDownstream();
        var response = await CreateService(downstream)
            .HandleAsync(n1, n2, n3, n4, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal("连接失败，参数异常", response.Result);
        Assert.Equal("error:请勿输入非法字符", response.Msg.Reason);
        Assert.Null(downstream.LastRequest);
    }

    [Fact]
    public async Task Handle_WhenStudentNumberShort_ShouldPassThroughToDownstream()
    {
        var downstream = new StubGraduationDownstream();
        await CreateService(downstream).HandleAsync(
            "123", "王岩", ApiKey, "1", cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(("123", "王岩", "normal", true), downstream.LastRequest);
    }

    [Fact]
    public async Task Handle_WhenNameIsXEscaped_ShouldDecodeUtf8BeforeCallingDownstream()
    {
        var downstream = new StubGraduationDownstream();
        await CreateService(downstream).HandleAsync(
            "2022050219", @"\xE6\x9D\xA8\xE9\xB9\x8F", ApiKey, "1",
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(("2022050219", "杨鹏", "normal", true), downstream.LastRequest);
    }

    [Theory]
    [InlineData("1", "normal")]
    [InlineData("2", "withoutThesis")]
    public async Task Handle_WhenApproved_ShouldWrapApprovedResponse(string n4, string expectedMode)
    {
        var downstream = new StubGraduationDownstream
        {
            Response = new GraduationDownstreamResponse(
                0, "正常", new GraduationDownstreamData("王岩", "2021010085", "博硕士研究生", true))
        };
        var response = await CreateService(downstream)
            .HandleAsync("2021010085", "王岩", ApiKey, n4, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal("连接正常", response.Result);
        Assert.Equal("1", response.Msg.AgreedLx);
        Assert.Equal("2021010085", response.Msg.StuNumber);
        Assert.Equal("王岩", response.Msg.StuName);
        Assert.Equal("已办自助离校", response.Msg.Reason);
        Assert.Equal(("2021010085", "王岩", expectedMode, true), downstream.LastRequest);

        // 输出 JSON 字段与旧 ASMX 一致，且不含不适用字段。
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(response));
        Assert.Equal("连接正常", json.RootElement.GetProperty("result").GetString());
        var msg = json.RootElement.GetProperty("msg");
        Assert.False(msg.TryGetProperty("stuClass", out _));
        Assert.Equal("1", msg.GetProperty("agreedLX").GetString());
    }

    [Fact]
    public async Task Handle_WhenUseCacheFalse_ShouldPassToDownstream()
    {
        var downstream = new StubGraduationDownstream();
        await CreateService(downstream).HandleAsync(
            "2021010085", "王岩", ApiKey, "1", useCache: false,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(("2021010085", "王岩", "normal", false), downstream.LastRequest);
    }

    [Fact]
    public async Task Handle_WhenDownstreamRejects_ShouldWrapRejectReason()
    {
        var downstream = new StubGraduationDownstream
        {
            Response = new GraduationDownstreamResponse(
                1, "LSP 中未检索到学工号", new GraduationDownstreamData("", "20210100851", "", false))
        };
        var response = await CreateService(downstream)
            .HandleAsync("20210100851", "王岩", ApiKey, "1", cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal("连接正常", response.Result);
        Assert.Equal("0", response.Msg.AgreedLx);
        Assert.Equal("LSP 中未检索到学工号", response.Msg.Reason);
        Assert.Equal("20210100851", response.Msg.StuNumber);
    }

    [Fact]
    public async Task Handle_WhenDownstreamUnavailable_ShouldReturnConnectionFailed()
    {
        var downstream = new StubGraduationDownstream { Response = null };
        var response = await CreateService(downstream)
            .HandleAsync("2021010085", "王岩", ApiKey, "1", cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal("连接失败", response.Result);
        Assert.Equal("error:数据异常", response.Msg.Reason);
    }

    [Fact]
    public async Task GraduationDownstream_ShouldSendUseCacheInRequestBody()
    {
        var handler = new CapturingHandler("""
            {"code":0,"msg":"正常","data":{"name":"王岩","readerId":"2021010085","readerType":"博硕士研究生","approved":true}}
            """);
        var downstream = new GraduationDownstream(
            new HttpClient(handler), Options.Create(AdapterOptions), NullLogger<GraduationDownstream>.Instance);

        var result = await downstream.PostGraduationAsync(
            "2021010085", "王岩", "normal", useCache: false, TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        using var json = JsonDocument.Parse(handler.CapturedBody!);
        Assert.False(json.RootElement.GetProperty("useCache").GetBoolean());
        Assert.Equal("normal", json.RootElement.GetProperty("mode").GetString());
    }

    private sealed class CapturingHandler(string body) : HttpMessageHandler
    {
        public string? CapturedBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CapturedBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            };
        }
    }

    private sealed class StubGraduationDownstream : IGraduationDownstream
    {
        public GraduationDownstreamResponse? Response { get; set; } =
            new(0, "正常", new GraduationDownstreamData("王岩", "2021010085", "博硕士研究生", true));
        public (string ReaderId, string Name, string Mode, bool UseCache)? LastRequest { get; private set; }

        public Task<GraduationDownstreamResponse?> PostGraduationAsync(
            string readerId, string name, string mode, bool useCache = true, CancellationToken cancellationToken = default)
        {
            LastRequest = (readerId, name, mode, useCache);
            return Task.FromResult(Response);
        }
    }
}
