using System.Net;
using Graduate.Leave.Adapter.Services;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Application;

public class HttpContextClientIpResolverTests
{
    private static HttpContextClientIpResolver CreateResolver(
        string? remoteIp = null,
        (string Key, string Value)[]? headers = null)
    {
        var context = new DefaultHttpContext();
        if (remoteIp is not null)
        {
            context.Connection.RemoteIpAddress = IPAddress.Parse(remoteIp);
        }

        if (headers is not null)
        {
            foreach (var (key, value) in headers)
            {
                context.Request.Headers[key] = value;
            }
        }

        var accessor = new HttpContextAccessor { HttpContext = context };
        return new HttpContextClientIpResolver(accessor);
    }

    [Fact]
    public void Resolve_WhenXRealIpPresent_ShouldPreferOverForwardedFor()
        => Assert.Equal("202.115.133.160", CreateResolver(
            "127.0.0.1",
            [("X-Real-IP", "202.115.133.160"), ("X-Forwarded-For", "1.1.1.1, 2.2.2.2")]).Resolve());

    [Fact]
    public void Resolve_WhenXForwardedForMultiple_ShouldTakeFirstClientIp()
        => Assert.Equal("202.115.133.174", CreateResolver(
            "127.0.0.1",
            [("X-Forwarded-For", "202.115.133.174, 10.0.0.1, 10.0.0.2")]).Resolve());

    [Theory]
    [InlineData("X-Real-IP", "202.115.133.160:54321", "202.115.133.160")]
    [InlineData("X-Forwarded-For", "202.115.133.160:54321, 10.0.0.1", "202.115.133.160")]
    public void Resolve_WhenHeaderCarriesPort_ShouldStripPort(string header, string value, string expected)
        => Assert.Equal(expected, CreateResolver("127.0.0.1", [(header, value)]).Resolve());

    [Theory]
    [InlineData("X-Real-IP", "::1", "::1")]
    [InlineData("X-Real-IP", "2001:db8::1", "2001:db8::1")]
    [InlineData("X-Forwarded-For", "[::1]:54321, 10.0.0.1", "::1")]
    public void Resolve_WhenIpv6_ShouldNotTruncate(string header, string value, string expected)
        => Assert.Equal(expected, CreateResolver("127.0.0.1", [(header, value)]).Resolve());

    [Theory]
    [InlineData("::ffff:202.115.133.160", "202.115.133.160")]
    [InlineData("::1", "::1")]
    public void Resolve_WhenRemoteIsIpv6_ShouldNormalize(string remoteIp, string expected)
        => Assert.Equal(expected, CreateResolver(remoteIp).Resolve());

    [Fact]
    public void Resolve_WhenXOriginalForCarriesPort_ShouldStripPort()
        => Assert.Equal("202.115.133.176", CreateResolver(
            "127.0.0.1", [("X-Original-For", "202.115.133.176:12345")]).Resolve());

    [Fact]
    public void Resolve_WhenNoHeaders_ShouldUseRemoteIpAddress()
        => Assert.Equal("202.115.133.160", CreateResolver("202.115.133.160").Resolve());

    [Fact]
    public void Resolve_WhenNoContext_ShouldFallback()
        => Assert.Equal("0.0.0.0", new HttpContextClientIpResolver(new HttpContextAccessor()).Resolve());
}
