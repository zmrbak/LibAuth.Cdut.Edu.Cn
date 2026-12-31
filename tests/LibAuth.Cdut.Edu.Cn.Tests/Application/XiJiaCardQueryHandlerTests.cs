using LibAuth.Cdut.Edu.Cn.Application.XiJia.Queries;
using LibAuth.Cdut.Edu.Cn.Application.XiJia.Queries.GetXiJiaCardByNumber;
using LibAuth.Cdut.Edu.Cn.Application.XiJia.Queries.GetXiJiaCardByPhysicalCard;
using LibAuth.Cdut.Edu.Cn.Application.XiJia.Queries.GetXiJiaCardByUserName;
using LibAuth.Cdut.Edu.Cn.Domain.XiJia;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Application;

/// <summary>一卡通三个 QueryHandler 的查询键、格式化与令牌失效重试测试。</summary>
public class XiJiaCardQueryHandlerTests
{
    private static readonly XiJiaSettings Settings = new() { AppKey = "key", AppSecret = "secret" };

    private static XiJiaCardQueryExecutor CreateExecutor(
        out StubTokenProvider tokenProvider,
        out StubXiJiaGateway gateway)
    {
        tokenProvider = new StubTokenProvider();
        gateway = new StubXiJiaGateway();
        return new XiJiaCardQueryExecutor(tokenProvider, gateway, Settings);
    }

    [Fact]
    public async Task GetByNumber_ShouldUseBHKeyAndFormatIndented()
    {
        var executor = CreateExecutor(out _, out var gateway);
        gateway.Response = "{\"name\":\"张三\"}";

        var payload = await new GetXiJiaCardByNumberQueryHandler(executor)
            .Handle(new GetXiJiaCardByNumberQuery("123"), CancellationToken.None);

        Assert.Contains("\n", payload);
        Assert.Contains("张三", payload);
        Assert.DoesNotContain("\\u", payload);
        Assert.Equal(("BH", "123"), Assert.Single(gateway.Queries));
    }

    [Fact]
    public async Task GetByUserName_ShouldUseXMKeyAndReturnRawJson()
    {
        var executor = CreateExecutor(out _, out var gateway);
        gateway.Response = "{\"name\":\"张三\"}";

        var payload = await new GetXiJiaCardByUserNameQueryHandler(executor)
            .Handle(new GetXiJiaCardByUserNameQuery("张三"), CancellationToken.None);

        Assert.Equal("{\"name\":\"张三\"}", payload);
        Assert.Equal(("XM", "张三"), Assert.Single(gateway.Queries));
    }

    [Theory]
    [InlineData("AAC68DE", true, "179071198")]
    [InlineData("123456", false, "123456")]
    public async Task GetByPhysicalCard_ShouldConvertHexWhenRequested(
        string cardMac, bool isHex, string expectedValue)
    {
        var executor = CreateExecutor(out _, out var gateway);
        gateway.Response = "{}";

        await new GetXiJiaCardByPhysicalCardQueryHandler(executor)
            .Handle(new GetXiJiaCardByPhysicalCardQuery(cardMac, isHex), CancellationToken.None);

        Assert.Equal(("KWLH", expectedValue), Assert.Single(gateway.Queries));
    }

    [Fact]
    public async Task Query_WhenEmptyResponse_ShouldInvalidateTokenAndRetry()
    {
        var executor = CreateExecutor(out var tokenProvider, out var gateway);
        gateway.Responses.Enqueue("");
        gateway.Responses.Enqueue("{\"ok\":true}");

        var payload = await new GetXiJiaCardByUserNameQueryHandler(executor)
            .Handle(new GetXiJiaCardByUserNameQuery("张三"), CancellationToken.None);

        Assert.Equal("{\"ok\":true}", payload);
        Assert.Equal(2, tokenProvider.GetCallCount);
        Assert.Equal(1, tokenProvider.InvalidateCallCount);
        Assert.Equal(2, gateway.Queries.Count);
    }

    private sealed class StubTokenProvider : IXiJiaTokenProvider
    {
        public int GetCallCount { get; private set; }
        public int InvalidateCallCount { get; private set; }

        public Task<string> GetAccessTokenAsync(string key, string secret)
        {
            GetCallCount++;
            return Task.FromResult("test-token");
        }

        public void Invalidate() => InvalidateCallCount++;
    }

    private sealed class StubXiJiaGateway : IXiJiaGateway
    {
        public string? Response { get; set; } = "{}";
        public Queue<string> Responses { get; } = new();
        public List<(string Key, string Value)> Queries { get; } = [];

        public Task<string?> GetAccessTokenAsync(string key, string secret) => Task.FromResult<string?>("test-token");

        public Task<string?> QueryAsync(string accessToken, CardQuery query)
        {
            Queries.Add((query.Key, query.Value));
            var response = Responses.Count > 0 ? Responses.Dequeue() : Response;
            return Task.FromResult<string?>(response);
        }
    }
}
