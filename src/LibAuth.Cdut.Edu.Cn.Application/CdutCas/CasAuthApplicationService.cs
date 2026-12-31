using System.Web;
using LibAuth.Cdut.Edu.Cn.Domain.CdutCas;

namespace LibAuth.Cdut.Edu.Cn.Application.CdutCas;

/// <summary>
/// CAS 认证用例编排：只负责业务流程，不关心 HTTP 与序列化细节。
/// </summary>
public sealed class CasAuthApplicationService(
    ICasAuthorizationStateStore stateStore,
    ICasGateway gateway,
    CallbackHostPolicy hostPolicy,
    CasSettings settings)
{
    private bool IsHostAllowed(string encodedUrl)
    {
        var decoded = HttpUtility.UrlDecode(encodedUrl);
        return hostPolicy.IsAllowed(CallbackUrl.FromDecoded(decoded), settings.CallBackHosts);
    }

    public string? BeginLogin(string serviceUrl)
    {
        if (!IsHostAllowed(serviceUrl)) return null;

        stateStore.RemoveExpired(DateTime.Now);
        var state = stateStore.Create(HttpUtility.UrlDecode(serviceUrl), DateTime.Now);

        var encodedRedirect = HttpUtility.UrlEncode(settings.RedirectUri + state.Id + "/");
        return gateway.BuildLoginUrl(encodedRedirect);
    }

    public string? BuildCallbackRedirect(string guid, string ticket)
    {
        var state = stateStore.Find(guid);
        return state is null ? null : $"{state.RedirectUri}?guid={guid}&ticket={ticket}";
    }

    public string? BeginLogout(string returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl) || !IsHostAllowed(returnUrl)) return null;

        var callback = settings.LogoutRedirectUri + "?returnUrl=" + HttpUtility.UrlEncode(returnUrl);
        return gateway.BuildLogoutUrl(HttpUtility.UrlEncode(callback));
    }

    public string? BuildLogoutCallback(string returnUrl) =>
        string.IsNullOrWhiteSpace(returnUrl) || !IsHostAllowed(returnUrl) ? null : returnUrl;

    public async Task<CasUser?> GetUserInfoAsync(string guid, string ticket)
    {
        var state = stateStore.Find(guid);
        if (state is null) return null;

        stateStore.Remove(guid);
        var service = settings.RedirectUri + guid + "/";
        var validateUrl = gateway.BuildValidateUrl(service, ticket);
        return await gateway.ValidateTicketAsync(validateUrl).ConfigureAwait(false);
    }
}
