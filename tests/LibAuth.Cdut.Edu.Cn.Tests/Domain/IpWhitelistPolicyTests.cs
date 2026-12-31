using LibAuth.Cdut.Edu.Cn.Domain.Security;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Domain;

/// <summary>IP 规则多种写法的匹配测试。</summary>
public class IpWhitelistPolicyTests
{
    [Theory]
    [InlineData("192.168.1.10", "192.168.1.10", true)]
    [InlineData("192.168.1.10", "192.168.1.11", false)]
    [InlineData("::1", "::1", true)]
    [InlineData("::ffff:192.168.1.10", "192.168.1.10", true)]
    [InlineData("202.115.133.0/24", "202.115.133.174", true)]
    [InlineData("202.115.133.0/24", "202.115.132.244", false)]
    [InlineData("2001:db8::/32", "2001:db8::1", true)]
    [InlineData("2001:db8::/32", "2001:db9::1", false)]
    [InlineData("202.115.133.*", "202.115.133.175", true)]
    [InlineData("192.168.*.*", "192.168.250.156", true)]
    [InlineData("192.168.1.10-192.168.1.20", "192.168.1.15", true)]
    [InlineData("192.168.1.10-192.168.1.20", "192.168.1.25", false)]
    [InlineData("0.0.0.0/0", "8.8.8.8", true)]
    public void IpAddressRule_ShouldMatchSupportedFormats(string ruleText, string candidate, bool expected)
    {
        var rule = IpAddressRule.Parse(ruleText);
        Assert.True(IpAddressRule.TryNormalize(candidate, out var address));
        Assert.Equal(expected, rule.IsMatch(address!));
    }

    [Theory]
    [InlineData("")]
    [InlineData("999.999.999.999")]
    [InlineData("202.115.133.0/33")]
    [InlineData("192.168.1.20-192.168.1.10")]
    public void IpAddressRule_WithInvalidText_ShouldFailParse(string ruleText)
    {
        Assert.False(IpAddressRule.TryParse(ruleText, out _));
    }

    [Fact]
    public void Policy_Parse_ShouldSupportMultipleEntriesSeparatedByDelimiters()
    {
        var policy = IpWhitelistPolicy.Parse(["202.115.133.0/24, 192.168.250.*", "10.0.0.1-10.0.0.5; ::1"]);

        Assert.True(policy.HasRules);
        Assert.True(policy.IsAllowed("202.115.133.160"));
        Assert.True(policy.IsAllowed("192.168.250.156"));
        Assert.True(policy.IsAllowed("10.0.0.3"));
        Assert.True(policy.IsAllowed("::1"));
        Assert.False(policy.IsAllowed("8.8.8.8"));
    }

    [Fact]
    public void Policy_WithNoRules_ShouldAllowAll()
    {
        var policy = IpWhitelistPolicy.Parse(["", "invalid-rule"]);

        Assert.False(policy.HasRules);
        Assert.True(policy.IsAllowed("8.8.8.8"));
        Assert.True(policy.IsAllowed((string?)null));
    }
}
