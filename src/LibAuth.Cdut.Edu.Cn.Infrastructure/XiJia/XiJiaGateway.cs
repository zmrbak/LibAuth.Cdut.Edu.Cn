using System.Net;
using System.Text.Json;
using LibAuth.Cdut.Edu.Cn.Domain.XiJia;

namespace LibAuth.Cdut.Edu.Cn.Infrastructure.XiJia;

/// <summary>一卡通外部服务网关。</summary>
public sealed class XiJiaGateway(IHttpClientFactory clientFactory) : IXiJiaGateway
{
    private const string CardQueryUrl = "http://d.cdut.edu.cn/open_api/customization/view_quebec/full";
    private const string AccessTokenUrl = "https://d.cdut.edu.cn/open_api/authentication/get_access_token";

    public async Task<string?> GetAccessTokenAsync(string key, string secret)
    {
        var url = AccessTokenUrl + $"?key={key}&secret={secret}";
        var content = await GetWebStringAsync(url).ConfigureAwait(false);
        if (string.IsNullOrEmpty(content)) return null;
        var token = JsonSerializer.Deserialize<AccessToken>(content);
        return token?.result?.access_token;
    }

    public async Task<string?> QueryAsync(string accessToken, CardQuery query)
    {
        var url = CardQueryUrl + $"?access_token={accessToken}&{query.Key}={query.Value}";
        return await GetWebStringAsync(url).ConfigureAwait(false);
    }

    private async Task<string> GetWebStringAsync(string url)
    {
        var result = await clientFactory.CreateClient().GetAsync(url).ConfigureAwait(false);
        return result.StatusCode == HttpStatusCode.OK
            ? await result.Content.ReadAsStringAsync().ConfigureAwait(false)
            : string.Empty;
    }
}
