using Microsoft.Extensions.Configuration;
using LibAuth.Cdut.Edu.Cn.Domain.CdutCas;

namespace LibAuth.Cdut.Edu.Cn.Infrastructure.CdutCas;

/// <summary>把 appsettings 的 <c>CdutCas</c> 节点适配为领域设置对象。</summary>
public static class CasSettingsProvider
{
    public static CasSettings ForCas(IConfiguration configuration) => new()
    {
        RedirectUri = configuration["CdutCas:RedirectUri"] ?? string.Empty,
        LogoutRedirectUri = configuration["CdutCas:LogoutRedirectUri"] ?? string.Empty,
        CallBackHosts = configuration.GetSection("CdutCas:CallBackHost")
            .GetChildren().Select(x => x.Value).Where(x => x is not null).Select(x => x!).ToArray()
    };
}
