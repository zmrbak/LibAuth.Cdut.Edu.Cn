using LibAuth.Cdut.Edu.Cn.Domain.XiJia;

namespace LibAuth.Cdut.Edu.Cn.Infrastructure.XiJia;

/// <summary>一卡通令牌提供器：缓存 token 并在失效时重新获取（保持原有 expired 语义）。</summary>
public sealed class XiJiaTokenProvider(IXiJiaGateway gateway) : IXiJiaTokenProvider
{
    private AccessToken? accessToken;

    public async Task<string> GetAccessTokenAsync(string key, string secret)
    {
        if (accessToken?.result?.access_token is null || accessToken.result.expired)
        {
            do
            {
                var token = await gateway.GetAccessTokenAsync(key, secret).ConfigureAwait(false);
                accessToken = token is null
                    ? null
                    : new AccessToken { result = new Result { access_token = token } };
            } while (accessToken is null);
        }
        return accessToken!.result!.access_token!;
    }

    public void Invalidate() => accessToken = null;
}
