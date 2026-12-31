using System.Text.Json;
using LibAuth.Cdut.Edu.Cn.Api.Filters;
using LibAuth.Cdut.Edu.Cn.Api.Security;
using LibAuth.Cdut.Edu.Cn.Application.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Application;

/// <summary>无参 [IpWhitelist] 特性按控制器名匹配配置、403 统一格式与放行逻辑的测试。</summary>
public class IpWhitelistAttributeTests
{
    private static readonly IpWhitelistOptions WhitelistOptions = new()
    {
        TrustForwardedHeaders = true,
        TrustedForwardedHeaders = ["X-Real-IP", "REMOTE-HOST", "X-Forwarded-For"],
        Policies = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Graduation"] = ["202.115.133.0/24", "::1"],
            ["Graduation/GetDetail"] = ["10.0.0.1"]
        }
    };

    private static async Task<(int StatusCode, string Body, bool NextCalled)> InvokeAsync(
        string controller,
        string action,
        string path,
        string? remoteIp = null,
        (string Key, string Value)[]? headers = null)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = path;
        httpContext.Response.Body = new MemoryStream();
        if (remoteIp is not null)
        {
            httpContext.Connection.RemoteIpAddress = System.Net.IPAddress.Parse(remoteIp);
        }

        if (headers is not null)
        {
            foreach (var (key, value) in headers)
            {
                httpContext.Request.Headers[key] = value;
            }
        }

        var services = new ServiceCollection();
        services.AddSingleton<IOptions<IpWhitelistOptions>>(Options.Create(WhitelistOptions));
        services.AddSingleton<IIpWhitelistPolicyProvider, IpWhitelistPolicyProvider>();
        services.AddSingleton<ClientIpResolver>();
        httpContext.RequestServices = services.BuildServiceProvider();

        var actionContext = new ActionContext(
            httpContext,
            new RouteData(),
            new ActionDescriptor
            {
                RouteValues = new Dictionary<string, string?> { ["controller"] = controller, ["action"] = action }
            });
        var executingContext = new ActionExecutingContext(
            actionContext, [], new Dictionary<string, object?>(), new object());

        var nextCalled = false;
        await new IpWhitelistAttribute().OnActionExecutionAsync(executingContext, () =>
        {
            nextCalled = true;
            return Task.FromResult(new ActionExecutedContext(actionContext, [], new object()));
        });

        httpContext.Response.Body.Position = 0;
        var body = await new StreamReader(httpContext.Response.Body).ReadToEndAsync();
        return (httpContext.Response.StatusCode, body, nextCalled);
    }

    [Fact]
    public async Task OnActionExecution_WhenIpInControllerPolicy_ShouldPass()
    {
        var (_, _, nextCalled) = await InvokeAsync("Graduation", "Check", "/Graduation",
            remoteIp: "127.0.0.1", headers: [("X-Real-IP", "202.115.133.160")]);
        Assert.True(nextCalled);
    }

    [Fact]
    public async Task OnActionExecution_WhenIpNotInControllerPolicy_ShouldReturn403YunTuFormat()
    {
        var (status, body, nextCalled) = await InvokeAsync("Graduation", "Check", "/Graduation",
            remoteIp: "10.0.0.9", headers: [("X-Real-IP", "10.0.0.9")]);

        Assert.False(nextCalled);
        Assert.Equal(403, status);
        using var json = JsonDocument.Parse(body);
        Assert.Equal(403, json.RootElement.GetProperty("code").GetInt32());
        Assert.Contains("10.0.0.9", json.RootElement.GetProperty("msg").GetString());
    }

    [Fact]
    public async Task OnActionExecution_WhenActionPolicyExists_ShouldOverrideControllerPolicy()
    {
        var (_, _, nextCalled) = await InvokeAsync("Graduation", "GetDetail", "/Graduation",
            remoteIp: "10.0.0.1", headers: [("X-Real-IP", "10.0.0.1")]);
        Assert.True(nextCalled);

        var (status, _, next2) = await InvokeAsync("Graduation", "GetDetail", "/Graduation",
            remoteIp: "202.115.133.160", headers: [("X-Real-IP", "202.115.133.160")]);
        Assert.False(next2);
        Assert.Equal(403, status);
    }

    [Fact]
    public async Task OnActionExecution_WhenNoPolicyConfigured_ShouldPass()
    {
        var (_, _, nextCalled) = await InvokeAsync("Reader", "GetDetail", "/Reader",
            remoteIp: "10.9.9.9", headers: [("X-Real-IP", "10.9.9.9")]);
        Assert.True(nextCalled);
    }

    [Fact]
    public async Task OnActionExecution_WhenForwardedHeaderIpv6_ShouldPass()
    {
        var (_, _, nextCalled) = await InvokeAsync("Graduation", "Check", "/Graduation",
            remoteIp: "127.0.0.1", headers: [("X-Real-IP", "::1")]);
        Assert.True(nextCalled);
    }

    [Fact]
    public async Task OnActionExecution_WhenRejectedOnXiJiaPath_ShouldReturnLspFormat()
    {
        WhitelistOptions.Policies["XiJia"] = ["192.168.240.0/20"];
        try
        {
            var (status, body, nextCalled) = await InvokeAsync("XiJia", "GetUserInfoByCardId", "/Xijia/Card/CardNumber/1",
                remoteIp: "10.0.0.9", headers: [("X-Real-IP", "10.0.0.9")]);

            Assert.False(nextCalled);
            Assert.Equal(403, status);
            using var json = JsonDocument.Parse(body);
            Assert.False(json.RootElement.GetProperty("success").GetBoolean());
            Assert.Equal(403, json.RootElement.GetProperty("errCode").GetInt32());
        }
        finally
        {
            WhitelistOptions.Policies.Remove("XiJia");
        }
    }
}
