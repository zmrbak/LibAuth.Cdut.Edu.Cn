using System.Net;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using LibAuth.Cdut.Edu.Cn.Application.Readers;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Authentication;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Caching;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Configuration;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Endpoints;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Http;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Readers;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Infrastructure;

/// <summary>
/// LSP 出口缓存测试：验证只读端点按请求内容缓存、写端点与失败不缓存、
/// useCache=false 刷新、缓存禁用（CacheMinutes=0）及并发合并。
/// </summary>
public class LibspResponseCacheTests
{
    private const string TokenJson = """
        {"access_token":"test-token","token_type":"bearer","expires_in":43199,"scope":"x"}
        """;

    private const string BasicInfoJson = """
        {"success":true,"message":"操作成功","errCode":0,"data":{"userId":1,"accountId":"A1","name":"张三"}}
        """;

    private static (LibspApiClient Client, StubHttpMessageHandler Handler) CreateClient(
        Func<CapturedRequest, HttpResponseMessage> businessResponder,
        int cacheMinutes = 5)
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
            CacheMinutes = cacheMinutes
        });

        var tokenProvider = new LibspTokenProvider(
            new LibspOAuthClient(httpClient, options, new LibspTokenResponseParser()),
            new LibspTokenStore());
        var responseCache = new LibspResponseCache(new MemoryCache(new MemoryCacheOptions()), options);
        var apiClient = new LibspApiClient(httpClient, tokenProvider, options, new LibspApiResponseParser(), responseCache);
        return (apiClient, handler);
    }

    private static int BusinessCalls(StubHttpMessageHandler handler)
        => handler.Requests.Count(r => !r.Uri.Contains("/oauth/token"));

    [Fact]
    public async Task PostAsync_ReadOnlyEndpoint_SecondCallUsesCache()
    {
        var (client, handler) = CreateClient(_ => StubHttpMessageHandler.Json(BasicInfoJson));
        var payload = new { type = "2", fieldValue = "A1" };

        var first = await client.PostAsync<ReaderInfoDto>(LibspApiEndpoints.ReaderBasicInfo, payload, TestContext.Current.CancellationToken);
        var second = await client.PostAsync<ReaderInfoDto>(LibspApiEndpoints.ReaderBasicInfo, payload, TestContext.Current.CancellationToken);

        Assert.True(first.Success);
        Assert.Equal(first.Data!.Name, second.Data!.Name);
        Assert.Equal(1, BusinessCalls(handler));
    }

    [Fact]
    public async Task PostAsync_DifferentPayload_DoesNotShareCache()
    {
        var (client, handler) = CreateClient(_ => StubHttpMessageHandler.Json(BasicInfoJson));

        await client.PostAsync<ReaderInfoDto>(LibspApiEndpoints.ReaderBasicInfo, new { type = "2", fieldValue = "A1" }, TestContext.Current.CancellationToken);
        await client.PostAsync<ReaderInfoDto>(LibspApiEndpoints.ReaderBasicInfo, new { type = "2", fieldValue = "A2" }, TestContext.Current.CancellationToken);

        Assert.Equal(2, BusinessCalls(handler));
    }

    [Fact]
    public async Task PostAsync_UseCacheFalse_BypassesReadAndRefreshesCache()
    {
        var calls = 0;
        var (client, handler) = CreateClient(_ =>
        {
            calls++;
            var json = "{\"success\":true,\"message\":\"操作成功\",\"errCode\":0,"
                + $"\"data\":{{\"userId\":{calls},\"accountId\":\"A1\",\"name\":\"第{calls}次\"}}}}";
            return StubHttpMessageHandler.Json(json);
        });
        var payload = new { type = "2", fieldValue = "A1" };

        var first = await client.PostAsync<ReaderInfoDto>(LibspApiEndpoints.ReaderBasicInfo, payload, TestContext.Current.CancellationToken);
        var cached = await client.PostAsync<ReaderInfoDto>(LibspApiEndpoints.ReaderBasicInfo, payload, TestContext.Current.CancellationToken);
        var refreshed = await client.PostAsync<ReaderInfoDto>(
            LibspApiEndpoints.ReaderBasicInfo, payload, TestContext.Current.CancellationToken, useCache: false);
        var afterRefresh = await client.PostAsync<ReaderInfoDto>(LibspApiEndpoints.ReaderBasicInfo, payload, TestContext.Current.CancellationToken);

        Assert.Equal("第1次", first.Data!.Name);
        Assert.Equal("第1次", cached.Data!.Name);
        Assert.Equal("第2次", refreshed.Data!.Name);
        Assert.Equal("第2次", afterRefresh.Data!.Name);
        Assert.Equal(2, BusinessCalls(handler));
    }

    [Fact]
    public async Task PostAsync_WriteEndpoint_IsNeverCached()
    {
        var (client, handler) = CreateClient(_ => StubHttpMessageHandler.Json(
            """{"success":true,"message":"操作成功","errCode":0,"data":{"retflag":"0","message":"02"}}"""));
        var payload = new { redrflag = "1", primaryId = "A1" };

        await client.PostAsync<object>(LibspApiEndpoints.ReaderLogoff, payload, TestContext.Current.CancellationToken);
        await client.PostAsync<object>(LibspApiEndpoints.ReaderLogoff, payload, TestContext.Current.CancellationToken);

        Assert.Equal(2, BusinessCalls(handler));
    }

    [Fact]
    public async Task PostAsync_FailedOrEmptyResponse_IsNotCached()
    {
        var (client, handler) = CreateClient(_ => StubHttpMessageHandler.Json(
            """{"success":false,"message":"读者不存在","errCode":1001,"data":null}"""));
        var payload = new { type = "2", fieldValue = "A1" };

        var first = await client.PostAsync<ReaderInfoDto>(LibspApiEndpoints.ReaderBasicInfo, payload, TestContext.Current.CancellationToken);
        var second = await client.PostAsync<ReaderInfoDto>(LibspApiEndpoints.ReaderBasicInfo, payload, TestContext.Current.CancellationToken);

        Assert.False(first.Success);
        Assert.False(second.Success);
        Assert.Equal(2, BusinessCalls(handler));
    }

    [Fact]
    public async Task GetAsync_ReadOnlyEndpoint_SecondCallUsesCache()
    {
        var (client, handler) = CreateClient(_ => StubHttpMessageHandler.Json(
            """{"success":true,"message":"操作成功","errCode":0,"data":{"data":[{"id":198,"name":"论文提交状态","content":""}],"totalCount":1,"userId":1}}"""));

        var first = await client.GetAsync<ReaderExtendFieldData>(
            $"{LibspApiEndpoints.ExtendFieldQuery}?primaryId=A1", TestContext.Current.CancellationToken);
        var second = await client.GetAsync<ReaderExtendFieldData>(
            $"{LibspApiEndpoints.ExtendFieldQuery}?primaryId=A1", TestContext.Current.CancellationToken);

        Assert.Single(first.Data!.Items!);
        Assert.Single(second.Data!.Items!);
        Assert.Equal(1, BusinessCalls(handler));
    }

    [Fact]
    public async Task CacheDisabled_CacheMinutesZero_AlwaysCallsBackend()
    {
        var (client, handler) = CreateClient(_ => StubHttpMessageHandler.Json(BasicInfoJson), cacheMinutes: 0);
        var payload = new { type = "2", fieldValue = "A1" };

        await client.PostAsync<ReaderInfoDto>(LibspApiEndpoints.ReaderBasicInfo, payload, TestContext.Current.CancellationToken);
        await client.PostAsync<ReaderInfoDto>(LibspApiEndpoints.ReaderBasicInfo, payload, TestContext.Current.CancellationToken);

        Assert.Equal(2, BusinessCalls(handler));
    }

    [Fact]
    public async Task ConcurrentSameKey_OnlyOneBackendCall()
    {
        var (client, handler) = CreateClient(_ => StubHttpMessageHandler.Json(BasicInfoJson));
        var payload = new { type = "2", fieldValue = "A1" };

        var tasks = Enumerable.Range(0, 8)
            .Select(_ => client.PostAsync<ReaderInfoDto>(LibspApiEndpoints.ReaderBasicInfo, payload, TestContext.Current.CancellationToken))
            .ToArray();
        await Task.WhenAll(tasks);

        Assert.All(tasks, t => Assert.True(t.Result.Success));
        Assert.Equal(1, BusinessCalls(handler));
    }

    [Theory]
    [InlineData(LibspApiEndpoints.ReaderBasicInfo, true)]
    [InlineData(LibspApiEndpoints.UserLoanDetail, true)]
    [InlineData(LibspApiEndpoints.ExtendFieldQuery, true)]
    [InlineData(LibspApiEndpoints.ReaderLogoff, false)]
    [InlineData(LibspApiEndpoints.ExtendFieldUpdate, false)]
    public void IsCacheable_ShouldMatchReadOnlyEndpointsOnly(string path, bool expected)
    {
        Assert.Equal(expected, LibspApiEndpoints.IsCacheable(path));
    }

    [Fact]
    public void IsCacheable_ShouldIgnoreQueryString()
    {
        Assert.True(LibspApiEndpoints.IsCacheable($"{LibspApiEndpoints.ExtendFieldQuery}?primaryId=A1"));
    }

    [Fact]
    public async Task InvalidateByTag_ShouldClearAllCachesRelatedToUser()
    {
        var cache = new LibspResponseCache(new MemoryCache(new MemoryCacheOptions()),
            Options.Create(new LibspOptions { CacheMinutes = 5 }));
        var ct = TestContext.Current.CancellationToken;

        // 同一用户的三类只读请求：基础信息（fieldValue）、欠费（primaryId）、扩展字段（查询串 primaryId）。
        var infoKey = LibspResponseCache.BuildKey(HttpMethod.Post, LibspApiEndpoints.ReaderBasicInfo,
            "{\"type\":\"2\",\"fieldValue\":\"A1\"}", typeof(ReaderInfoDto));
        var loanKey = LibspResponseCache.BuildKey(HttpMethod.Post, LibspApiEndpoints.UserLoanDetail,
            "{\"userIdType\":\"01\",\"primaryId\":\"A1\"}", typeof(object));
        var extendKey = LibspResponseCache.BuildKey(HttpMethod.Get,
            $"{LibspApiEndpoints.ExtendFieldQuery}?primaryId=A1", null, typeof(ReaderExtendFieldData));

        var info = new LibspApiResponse<ReaderInfoDto>(true, 0, "ok", new ReaderInfoDto { AccountId = "A1" });
        await cache.GetOrAddAsync(infoKey, true, ["A1"], _ => ["A1"], _ => Task.FromResult(info), ct);
        await cache.GetOrAddAsync(loanKey, true, ["A1"], _ => ["A1"],
            _ => Task.FromResult(new LibspApiResponse<object>(true, 0, "ok", new { })), ct);
        await cache.GetOrAddAsync(extendKey, true, ["A1"], _ => ["A1"],
            _ => Task.FromResult(new LibspApiResponse<ReaderExtendFieldData>(true, 0, "ok", new ReaderExtendFieldData())), ct);

        // 另一个用户的缓存不应受影响。
        var otherKey = LibspResponseCache.BuildKey(HttpMethod.Post, LibspApiEndpoints.ReaderBasicInfo,
            "{\"type\":\"2\",\"fieldValue\":\"A2\"}", typeof(ReaderInfoDto));
        await cache.GetOrAddAsync(otherKey, true, ["A2"], _ => ["A2"],
            _ => Task.FromResult(new LibspApiResponse<ReaderInfoDto>(true, 0, "ok", new ReaderInfoDto { AccountId = "A2" })), ct);

        cache.InvalidateByTag("A1");

        var calls = 0;
        await cache.GetOrAddAsync(infoKey, true, ["A1"], _ => ["A1"], _ => { calls++; return Task.FromResult(info); }, ct);
        await cache.GetOrAddAsync(loanKey, true, ["A1"], _ => ["A1"], _ => { calls++; return Task.FromResult(new LibspApiResponse<object>(true, 0, "ok", new { })); }, ct);
        await cache.GetOrAddAsync(extendKey, true, ["A1"], _ => ["A1"], _ => { calls++; return Task.FromResult(new LibspApiResponse<ReaderExtendFieldData>(true, 0, "ok", new ReaderExtendFieldData())); }, ct);
        await cache.GetOrAddAsync(otherKey, true, ["A2"], _ => ["A2"], _ => { calls++; return Task.FromResult(new LibspApiResponse<ReaderInfoDto>(true, 0, "ok", new ReaderInfoDto { AccountId = "A2" })); }, ct);

        Assert.Equal(3, calls); // A1 的三条缓存被清空并重新加载，A2 仍命中缓存。
    }

    [Fact]
    public async Task GetOrAddWithMetaAsync_CacheHitShouldKeepOriginalFetchedAt()
    {
        var clock = new FakeTimeProvider();
        var cache = new LibspResponseCache(new MemoryCache(new MemoryCacheOptions()),
            Options.Create(new LibspOptions { CacheMinutes = 5 }), clock);
        var ct = TestContext.Current.CancellationToken;
        var key = LibspResponseCache.BuildKey(HttpMethod.Post, LibspApiEndpoints.ReaderBasicInfo, "{}", typeof(ReaderInfoDto));
        var calls = 0;
        Func<CancellationToken, Task<LibspApiResponse<ReaderInfoDto>>> factory = _ =>
        {
            calls++;
            return Task.FromResult(new LibspApiResponse<ReaderInfoDto>(true, 0, "ok", new ReaderInfoDto { AccountId = "A1" }));
        };

        var first = await cache.GetOrAddWithMetaAsync(key, true, ["A1"], _ => [], factory, ct);
        clock.Advance(TimeSpan.FromMinutes(2));
        var hit = await cache.GetOrAddWithMetaAsync(key, true, ["A1"], _ => [], factory, ct);

        Assert.Equal(1, calls);
        Assert.Equal(first.FetchedAt, hit.FetchedAt);
    }

    [Fact]
    public async Task GetOrAddWithMetaAsync_UseCacheFalseShouldRefreshFetchedAt()
    {
        var clock = new FakeTimeProvider();
        var cache = new LibspResponseCache(new MemoryCache(new MemoryCacheOptions()),
            Options.Create(new LibspOptions { CacheMinutes = 5 }), clock);
        var ct = TestContext.Current.CancellationToken;
        var key = LibspResponseCache.BuildKey(HttpMethod.Post, LibspApiEndpoints.ReaderBasicInfo, "{}", typeof(ReaderInfoDto));
        Func<CancellationToken, Task<LibspApiResponse<ReaderInfoDto>>> factory = _ =>
            Task.FromResult(new LibspApiResponse<ReaderInfoDto>(true, 0, "ok", new ReaderInfoDto { AccountId = "A1" }));

        var first = await cache.GetOrAddWithMetaAsync(key, true, ["A1"], _ => [], factory, ct);
        clock.Advance(TimeSpan.FromMinutes(2));
        var refreshed = await cache.GetOrAddWithMetaAsync(key, false, ["A1"], _ => [], factory, ct);

        Assert.True(refreshed.FetchedAt > first.FetchedAt);
    }

    [Fact]
    public async Task InvalidateByTag_ShouldPreventInFlightWriteBack()
    {
        var cache = new LibspResponseCache(new MemoryCache(new MemoryCacheOptions()),
            Options.Create(new LibspOptions { CacheMinutes = 5 }));
        var ct = TestContext.Current.CancellationToken;
        var key = LibspResponseCache.BuildKey(HttpMethod.Post, LibspApiEndpoints.ReaderBasicInfo, "{}", typeof(ReaderInfoDto));
        var gate = new TaskCompletionSource<bool>();

        var pending = cache.GetOrAddAsync(key, true, ["A1"], _ => ["A1"], async _ =>
        {
            await gate.Task;
            return new LibspApiResponse<ReaderInfoDto>(true, 0, "ok", new ReaderInfoDto { AccountId = "A1" });
        }, ct);

        cache.InvalidateByTag("A1");
        gate.SetResult(true);
        await pending;

        var calls = 0;
        await cache.GetOrAddAsync(key, true, ["A1"], _ => ["A1"],
            _ => { calls++; return Task.FromResult(new LibspApiResponse<ReaderInfoDto>(true, 0, "ok", new ReaderInfoDto { AccountId = "A1" })); }, ct);
        Assert.Equal(1, calls); // 在途旧响应未写回缓存。
    }

    private sealed class FakeTimeProvider : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 12, 30, 10, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan delta) => _now += delta;
    }
}
