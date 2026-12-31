using System.Web;
using LibAuth.Cdut.Edu.Cn.Application.CdutCas;
using LibAuth.Cdut.Edu.Cn.Domain.CdutCas;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Application;

public class CasAuthApplicationServiceTests
{
    private const string RedirectUri = "https://libAuth.cdut.edu.cn/connect/cdutcas/redirect/";
    private const string LogoutRedirectUri = "https://libAuth.cdut.edu.cn/connect/cdutcas/logout/callback";

    private static CasAuthApplicationService CreateService(
        out StubCasGateway gateway,
        out StubCasAuthorizationStateStore stateStore)
    {
        gateway = new StubCasGateway();
        stateStore = new StubCasAuthorizationStateStore();
        var settings = new CasSettings
        {
            RedirectUri = RedirectUri,
            LogoutRedirectUri = LogoutRedirectUri,
            CallBackHosts = ["libic.cdut.edu.cn", "localhost"]
        };
        return new CasAuthApplicationService(stateStore, gateway, new CallbackHostPolicy(), settings);
    }

    [Fact]
    public void BeginLogin_WhenHostAllowed_ShouldCreateStateAndReturnLoginUrl()
    {
        var service = CreateService(out var gateway, out var stateStore);
        var url = service.BeginLogin("https://libic.cdut.edu.cn/home");

        Assert.NotNull(url);
        Assert.StartsWith("https://cas.paas.cdut.edu.cn/cas/login?service=", url);
        Assert.Single(stateStore.Items);
        Assert.Contains(HttpUtility.UrlEncode(RedirectUri + stateStore.Items[0].Id + "/"), url);
    }

    [Fact]
    public void BeginLogin_WhenHostNotAllowed_ShouldReturnNullWithoutState()
    {
        var service = CreateService(out _, out var stateStore);

        Assert.Null(service.BeginLogin("https://evil.example.com/home"));
        Assert.Empty(stateStore.Items);
    }

    [Fact]
    public void BeginLogin_WhenUrlMalformed_ShouldReturnNullWithoutThrowing()
    {
        var service = CreateService(out _, out var stateStore);

        Assert.Null(service.BeginLogin("not-a-url"));
        Assert.Empty(stateStore.Items);
    }

    [Fact]
    public void BuildCallbackRedirect_ShouldCombineStateRedirectWithGuidAndTicket()
    {
        var service = CreateService(out _, out var stateStore);
        service.BeginLogin("https://libic.cdut.edu.cn/home");
        var state = Assert.Single(stateStore.Items);

        var location = service.BuildCallbackRedirect(state.Id, "ST-123");

        Assert.Equal($"{state.RedirectUri}?guid={state.Id}&ticket=ST-123", location);
    }

    [Fact]
    public async Task GetUserInfoAsync_ShouldConsumeStateAndReturnCasUser()
    {
        var service = CreateService(out var gateway, out var stateStore);
        service.BeginLogin("https://libic.cdut.edu.cn/home");
        var state = Assert.Single(stateStore.Items);
        gateway.User = new CasUser { CardId = "123", UserName = "张三", TypeName = "教师", DeptName = "图书馆" };

        var user = await service.GetUserInfoAsync(state.Id, "ST-123");

        Assert.NotNull(user);
        Assert.Equal("张三", user.UserName);
        Assert.Empty(stateStore.Items);
        Assert.Equal($"{RedirectUri}{state.Id}/", gateway.LastValidateService);
        Assert.Equal("ST-123", gateway.LastValidateTicket);
    }

    [Fact]
    public async Task GetUserInfoAsync_WhenStateMissing_ShouldReturnNull()
    {
        var service = CreateService(out _, out _);

        Assert.Null(await service.GetUserInfoAsync("unknown", "ST-123"));
    }

    [Fact]
    public void BeginLogout_And_BuildLogoutCallback_ShouldRespectHostPolicy()
    {
        var service = CreateService(out var gateway, out _);

        var location = service.BeginLogout("https://libic.cdut.edu.cn/home");
        Assert.NotNull(location);
        Assert.StartsWith("https://cas.paas.cdut.edu.cn/cas/logout?service=", location);
        Assert.Equal("https://libic.cdut.edu.cn/home", service.BuildLogoutCallback("https://libic.cdut.edu.cn/home"));
        Assert.Null(service.BeginLogout("https://evil.example.com/home"));
        Assert.Null(service.BuildLogoutCallback("https://evil.example.com/home"));
    }

    private sealed class StubCasGateway : ICasGateway
    {
        public CasUser? User { get; set; }
        public string? LastValidateService { get; private set; }
        public string? LastValidateTicket { get; private set; }

        public string BuildLoginUrl(string encodedService)
            => "https://cas.paas.cdut.edu.cn/cas/login?service=" + encodedService;
        public string BuildValidateUrl(string service, string ticket)
        {
            LastValidateService = service;
            LastValidateTicket = ticket;
            return "https://cas.paas.cdut.edu.cn/cas/serviceValidate";
        }
        public string BuildLogoutUrl(string encodedCallback)
            => "https://cas.paas.cdut.edu.cn/cas/logout?service=" + encodedCallback;
        public Task<CasUser?> ValidateTicketAsync(string validateUrl) => Task.FromResult(User);
    }

    private sealed class StubCasAuthorizationStateStore : ICasAuthorizationStateStore
    {
        public List<CasOAuth2Model> Items { get; } = [];
        public CasOAuth2Model Create(string redirectUri, DateTime now)
        {
            var item = new CasOAuth2Model { RedirectUri = redirectUri };
            Items.Add(item);
            return item;
        }
        public CasOAuth2Model? Find(string id) => Items.FirstOrDefault(x => x.Id == id);
        public void Remove(string id) => Items.RemoveAll(x => x.Id == id);
        public void RemoveExpired(DateTime now) => Items.RemoveAll(x => x.ExpiresIn < now);
    }
}
