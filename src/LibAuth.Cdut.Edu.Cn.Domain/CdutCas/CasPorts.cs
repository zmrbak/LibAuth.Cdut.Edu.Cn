namespace LibAuth.Cdut.Edu.Cn.Domain.CdutCas;

/// <summary>CAS 授权状态仓储接口。</summary>
public interface ICasAuthorizationStateStore
{
    CasOAuth2Model Create(string redirectUri, DateTime now);
    CasOAuth2Model? Find(string id);
    void Remove(string id);
    void RemoveExpired(DateTime now);
}

/// <summary>CAS 用户基本信息（领域模型）。</summary>
public sealed class CasUser
{
    public string CardId { get; set; } = default!;
    public string UserName { get; set; } = default!;
    public string TypeName { get; set; } = default!;
    public string DeptName { get; set; } = default!;
}

/// <summary>CAS 外部服务网关接口。</summary>
public interface ICasGateway
{
    string BuildLoginUrl(string encodedService);
    string BuildValidateUrl(string service, string ticket);
    string BuildLogoutUrl(string encodedCallback);
    Task<CasUser?> ValidateTicketAsync(string validateUrl);
}

/// <summary>CAS 配置快照。</summary>
public sealed class CasSettings
{
    public string RedirectUri { get; init; } = default!;
    public string LogoutRedirectUri { get; init; } = default!;
    public IReadOnlyList<string> CallBackHosts { get; init; } = Array.Empty<string>();
}
