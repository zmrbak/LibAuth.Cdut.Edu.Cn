using LibAuth.Cdut.Edu.Cn.Application.Security;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Application;

/// <summary>
/// 针对 Nginx 反代配置的真实客户端 IP 提取测试。
/// </summary>
public class ClientIpExtractorTests
{
    private static readonly string[] DefaultHeaders = IpWhitelistOptions.DefaultTrustedForwardedHeaders;

    [Fact]
    public void Extract_ShouldPreferXRealIp()
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["X-Real-IP"] = "202.115.133.160",
            ["REMOTE-HOST"] = "10.0.0.1",
            ["X-Forwarded-For"] = "1.2.3.4, 10.0.0.1"
        };

        var ip = ClientIpExtractor.Extract("127.0.0.1", headers, true, DefaultHeaders);

        Assert.Equal("202.115.133.160", ip);
    }

    [Fact]
    public void Extract_WhenXRealIpMissing_ShouldUseRemoteHost()
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["REMOTE-HOST"] = "202.115.133.174",
            ["X-Forwarded-For"] = "1.2.3.4, 202.115.133.174"
        };

        var ip = ClientIpExtractor.Extract("127.0.0.1", headers, true, DefaultHeaders);

        Assert.Equal("202.115.133.174", ip);
    }

    [Fact]
    public void Extract_FromXForwardedFor_ShouldTakeRightmostAddressToAvoidSpoofedFirstEntry()
    {
        // 客户端伪造首项 8.8.8.8；$proxy_add_x_forwarded_for 追加的末尾地址才是 Nginx 看到的真实来源。
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["X-Forwarded-For"] = "8.8.8.8, 192.168.1.5, 202.115.133.175"
        };

        var ip = ClientIpExtractor.Extract("127.0.0.1", headers, true, DefaultHeaders);

        Assert.Equal("202.115.133.175", ip);
    }

    [Fact]
    public void Extract_WhenTrustDisabled_ShouldIgnoreForwardedHeadersAndUseRemoteIp()
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["X-Real-IP"] = "202.115.133.160"
        };

        var ip = ClientIpExtractor.Extract("127.0.0.1", headers, false, DefaultHeaders);

        Assert.Equal("127.0.0.1", ip);
    }

    [Theory]
    [InlineData("202.115.133.160:54321", "202.115.133.160")]
    [InlineData("[::1]:54321", "::1")]
    [InlineData("::ffff:202.115.133.160", "202.115.133.160")]
    public void Normalize_ShouldStripPortAndNormalizeMappedIpv6(string raw, string expected)
    {
        Assert.Equal(expected, ClientIpExtractor.Normalize(raw));
    }

    [Fact]
    public void Extract_WhenNoHeaders_ShouldFallbackToRemoteIp()
    {
        var ip = ClientIpExtractor.Extract("::ffff:192.168.1.10", new Dictionary<string, string>(), true, DefaultHeaders);

        Assert.Equal("192.168.1.10", ip);
    }

    [Fact]
    public void Extract_WithCustomHeaderPriority_ShouldRespectOrder()
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["X-Real-IP"] = "10.0.0.1",
            ["X-Forwarded-For"] = "202.115.133.176"
        };

        var ip = ClientIpExtractor.Extract("127.0.0.1", headers, true, ["X-Forwarded-For", "X-Real-IP"]);

        Assert.Equal("202.115.133.176", ip);
    }
}
