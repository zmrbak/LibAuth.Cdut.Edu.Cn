using Microsoft.Extensions.Options;
using LibAuth.Cdut.Edu.Cn.Application.Security;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Application;

/// <summary>策略提供程序按候选键解析配置、未配置时放行的测试。</summary>
public class IpWhitelistPolicyProviderTests
{
    private static IpWhitelistPolicyProvider CreateProvider() => new(Options.Create(new IpWhitelistOptions
    {
        Policies = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["GetLibUsersLX"] = ["202.115.133.0/24"],
            ["YunTuController/GetCardInfo"] = ["192.168.*.*"],
            ["EmptyPolicy"] = [""]
        }
    }));

    [Fact]
    public void GetPolicy_ShouldMatchByCandidateOrderAndBeCaseInsensitive()
    {
        var provider = CreateProvider();

        Assert.NotNull(provider.GetPolicy("GetLibUsersLX/GetUserInFoLX", "getlibuserslx"));
        Assert.NotNull(provider.GetPolicy("yuntucontroller/getcardinfo"));
        Assert.True(provider.GetPolicy("GetLibUsersLX")!.IsAllowed("202.115.133.160"));
        Assert.False(provider.GetPolicy("GetLibUsersLX")!.IsAllowed("10.0.0.1"));
    }

    [Fact]
    public void GetPolicy_WhenNoConfiguredPolicy_ShouldReturnNull()
    {
        var provider = CreateProvider();

        Assert.Null(provider.GetPolicy("UnconfiguredController/Action", "UnconfiguredController"));
        Assert.Null(provider.GetPolicy("EmptyPolicy"));
    }
}
