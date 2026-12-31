using System.Text.Json;
using Graduate.Leave.Adapter.Configuration;
using Graduate.Leave.Adapter.Filters;
using Graduate.Leave.Adapter.Security;
using Graduate.Leave.Adapter.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Application;

/// <summary>Adapter 无参 [IpWhitelist] 特性的 IP 规则匹配与 ASMX 拒绝格式测试。</summary>
public class AdapterIpWhitelistAttributeTests
{
    [Theory]
    [InlineData("202.115.133.174", "202.115.133.0/24")]       // CIDR
    [InlineData("192.168.1.15", "192.168.1.10-192.168.1.20")] // 区间
    [InlineData("202.115.133.9", "202.115.133.*")]            // 通配符
    [InlineData("::1", "::1")]                                // IPv6
    public async Task OnActionExecution_WhenIpMatchesRule_ShouldCallNext(string ip, string rule)
    {
        var (_, nextCalled) = await InvokeAsync(ip, Policies(rule));
        Assert.True(nextCalled);
    }

    [Fact]
    public async Task OnActionExecution_WhenIpNotAllowed_ShouldReturnAsmxForbiddenFormat()
    {
        var (result, nextCalled) = await InvokeAsync("10.0.0.1", Policies("202.115.133.0/24"));

        Assert.False(nextCalled);
        var jsonResult = Assert.IsType<JsonResult>(result);
        Assert.Equal(200, jsonResult.StatusCode);
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(jsonResult.Value));
        Assert.Equal("连接失败，IP非法访问", json.RootElement.GetProperty("result").GetString());
        var msg = json.RootElement.GetProperty("msg");
        Assert.Equal("error:请勿输入非法字符", msg.GetProperty("reason").GetString());
        Assert.Equal("", msg.GetProperty("stuClass").GetString());
        Assert.False(msg.TryGetProperty("agreedLX", out _));
    }

    [Fact]
    public async Task OnActionExecution_WhenNoPolicyConfigured_ShouldRejectByDefault()
    {
        var (_, nextCalled) = await InvokeAsync("202.115.133.160", new IpWhitelistOptions());
        Assert.False(nextCalled);
    }

    [Fact]
    public async Task OnActionExecution_WhenActionLevelPolicyExists_ShouldOverrideControllerPolicy()
    {
        var policies = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["GetLibUsersLX"] = ["202.115.133.0/24"],
            ["GetLibUsersLX/GetUserInFoLX"] = ["10.0.0.1"]
        };

        Assert.True((await InvokeAsync("10.0.0.1", new IpWhitelistOptions { Policies = policies })).NextCalled);
        Assert.False((await InvokeAsync("202.115.133.160", new IpWhitelistOptions { Policies = policies })).NextCalled);
    }

    private static IpWhitelistOptions Policies(params string[] rules) => new()
    {
        Policies = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["GetLibUsersLX"] = rules
        }
    };

    private static async Task<(IActionResult? Result, bool NextCalled)> InvokeAsync(
        string ip, IpWhitelistOptions options)
    {
        var httpContext = new DefaultHttpContext();
        var services = new ServiceCollection();
        services.AddSingleton<IOptions<IpWhitelistOptions>>(Options.Create(options));
        services.AddSingleton<IIpWhitelistPolicyProvider, IpWhitelistPolicyProvider>();
        services.AddSingleton<IClientIpResolver>(new StubIpResolver(ip));
        httpContext.RequestServices = services.BuildServiceProvider();

        var actionContext = new ActionContext(
            httpContext,
            new RouteData(),
            new ActionDescriptor
            {
                RouteValues = new Dictionary<string, string?>
                {
                    ["controller"] = "GetLibUsersLX",
                    ["action"] = "GetUserInFoLX"
                }
            });
        var executingContext = new ActionExecutingContext(
            actionContext, [], new Dictionary<string, object?>(), new object());

        var nextCalled = false;
        await new IpWhitelistAttribute().OnActionExecutionAsync(executingContext, () =>
        {
            nextCalled = true;
            return Task.FromResult(new ActionExecutedContext(actionContext, [], new object()));
        });

        return (executingContext.Result, nextCalled);
    }

    private sealed class StubIpResolver(string ip) : IClientIpResolver
    {
        public string Resolve() => ip;
    }
}
