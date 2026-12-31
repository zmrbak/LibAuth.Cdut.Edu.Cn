using System.Net;
using System.Text;
using System.Web;
using System.Xml.Serialization;
using LibAuth.Cdut.Edu.Cn.Domain.CdutCas;

namespace LibAuth.Cdut.Edu.Cn.Infrastructure.CdutCas;

/// <summary>
/// CAS 外部服务网关：URL 构造 + HTTP 调用 + XML 反序列化。
/// 保持原有 URL 拼接与状态码语义。
/// </summary>
public sealed class CasGateway(IHttpClientFactory clientFactory) : ICasGateway
{
    private const string LoginUrl = "https://cas.paas.cdut.edu.cn/cas/login";
    private const string ValidateUrl = "https://cas.paas.cdut.edu.cn/cas/serviceValidate";
    private const string LogoutUrl = "https://cas.paas.cdut.edu.cn/cas/logout";

    public string BuildLoginUrl(string encodedService) => LoginUrl + "?service=" + encodedService;

    public string BuildValidateUrl(string service, string ticket) =>
        ValidateUrl + $"?service={HttpUtility.UrlEncode(service)}&ticket={ticket}";

    public string BuildLogoutUrl(string encodedCallback) => LogoutUrl + "?service=" + encodedCallback;

    public async Task<CasUser?> ValidateTicketAsync(string validateUrl)
    {
        var result = await clientFactory.CreateClient().GetAsync(validateUrl).ConfigureAwait(false);
        if (result.StatusCode != HttpStatusCode.OK) return null;

        var content = await result.Content.ReadAsStringAsync().ConfigureAwait(false);
        var serializer = new XmlSerializer(typeof(serviceResponse));
        using var stream = new MemoryStream(Encoding.Default.GetBytes(content), false);
        var xml = serializer.Deserialize(stream) as serviceResponse;
        if (xml is null) return null;

        return new CasUser
        {
            CardId = xml.authenticationSuccess.user.ToString(),
            UserName = xml.authenticationSuccess.attributes.userName,
            TypeName = xml.authenticationSuccess.attributes.typeName,
            DeptName = xml.authenticationSuccess.attributes.deptName
        };
    }
}
