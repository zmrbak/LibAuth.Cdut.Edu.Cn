using Microsoft.Extensions.Configuration;
using LibAuth.Cdut.Edu.Cn.Domain.XiJia;

namespace LibAuth.Cdut.Edu.Cn.Infrastructure.XiJia;

/// <summary>把 appsettings 的 <c>XiJia</c> 节点适配为领域设置对象。</summary>
public static class XiJiaSettingsProvider
{
    public static XiJiaSettings ForXiJia(IConfiguration configuration) => new()
    {
        AppKey = configuration["XiJia:AppKey"] ?? string.Empty,
        AppSecret = configuration["XiJia:AppSecret"] ?? string.Empty
    };
}
