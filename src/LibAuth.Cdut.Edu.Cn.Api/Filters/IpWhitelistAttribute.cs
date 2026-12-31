using LibAuth.Cdut.Edu.Cn.Api.Errors;
using LibAuth.Cdut.Edu.Cn.Api.Security;
using LibAuth.Cdut.Edu.Cn.Application.Common;
using LibAuth.Cdut.Edu.Cn.Application.Security;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace LibAuth.Cdut.Edu.Cn.Api.Filters;

/// <summary>
/// IP 白名单访问控制特性（无参）：可标注在控制器或 Action 上，按控制器名自动匹配配置中的白名单。
/// <para>
/// 仅当 <c>IpWhitelist:Policies</c> 中存在对应策略配置时才启用过滤：
/// 依次尝试 <c>控制器名/Action名</c>、<c>控制器名</c> 作为配置键（如 <c>Policies:Graduation</c>）。
/// 未配置任何策略时不生效（放行）；命中策略但来源 IP 不在允许列表中时返回 403。
/// </para>
/// <example>
/// <code>
/// [IpWhitelist]   // 标注在控制器上，使用控制器名作为配置键；标注在 Action 上可优先匹配 控制器名/Action名
/// </code>
/// </example>
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class IpWhitelistAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var services = context.HttpContext.RequestServices;
        var provider = services.GetRequiredService<IIpWhitelistPolicyProvider>();
        var ipResolver = services.GetRequiredService<ClientIpResolver>();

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
        if (policy is null)
        {
            // 未配置允许访问的 IP 列表 -> 不启用过滤。
            await next();
            return;
        }

        var clientIp = ipResolver.Resolve(context.HttpContext);
        if (clientIp is not null && policy.IsAllowed(clientIp))
        {
            await next();
            return;
        }

        await ErrorResponseWriter.WriteAsync(context.HttpContext, new ErrorResponse(
            403,
            403,
            $"IP 地址 {clientIp ?? "未知"} 不在允许访问列表中。"));
    }
}
