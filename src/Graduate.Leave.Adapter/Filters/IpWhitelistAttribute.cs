using System.Text.Encodings.Web;
using System.Text.Json;
using Graduate.Leave.Adapter.Security;
using Graduate.Leave.Adapter.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace Graduate.Leave.Adapter.Filters;

/// <summary>
/// IP 白名单访问控制特性（无参）：可标注在控制器或 Action 上，按控制器名匹配 <c>IpWhitelist:Policies</c> 中的策略。
/// <para>
/// 依次尝试 <c>控制器名/Action名</c>、<c>控制器名</c> 作为配置键；未配置任何规则时默认拒绝，
/// 命中策略但来源 IP 不在允许列表中时返回原 ASMX 格式「连接失败，IP非法访问」（HTTP 200），对外契约不变。
/// </para>
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class IpWhitelistAttribute : Attribute, IAsyncActionFilter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var services = context.HttpContext.RequestServices;
        var provider = services.GetRequiredService<IIpWhitelistPolicyProvider>();
        var ipResolver = services.GetRequiredService<IClientIpResolver>();

        context.ActionDescriptor.RouteValues.TryGetValue("controller", out var controller);
        context.ActionDescriptor.RouteValues.TryGetValue("action", out var action);

        var candidates = new List<string>();
        if (!string.IsNullOrWhiteSpace(controller) && !string.IsNullOrWhiteSpace(action))
        {
            candidates.Add($"{controller}/{action}");
        }

        if (!string.IsNullOrWhiteSpace(controller))
        {
            candidates.Add(controller);
        }

        var policy = provider.GetPolicy(candidates.ToArray());
        // 未配置任何白名单规则时默认拒绝（保持原 ASMX 白名单必须命中的语义）。
        var ip = ipResolver.Resolve();
        if (policy is not null && policy.HasRules && policy.IsAllowed(ip))
        {
            return next();
        }

        context.Result = new JsonResult(LeaveAdapterResponseFactory.IpForbidden(), JsonOptions)
        {
            StatusCode = StatusCodes.Status200OK
        };
        return Task.CompletedTask;
    }
}
