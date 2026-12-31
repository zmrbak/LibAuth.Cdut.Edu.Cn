using Graduate.Leave.Adapter.Configuration;
using Microsoft.Extensions.Options;

namespace Graduate.Leave.Adapter.Security;

/// <summary>默认策略提供器：启动时将 <see cref="IpWhitelistOptions.Policies"/> 预解析为 <see cref="IpWhitelistPolicy"/> 并缓存。</summary>
public sealed class IpWhitelistPolicyProvider(IOptions<IpWhitelistOptions> options) : IIpWhitelistPolicyProvider
{
    private readonly Dictionary<string, IpWhitelistPolicy> _policies = Build(options.Value.Policies);

    private static Dictionary<string, IpWhitelistPolicy> Build(Dictionary<string, string[]>? configured)
    {
        var result = new Dictionary<string, IpWhitelistPolicy>(StringComparer.OrdinalIgnoreCase);
        if (configured is null) return result;

        foreach (var (key, entries) in configured)
        {
            if (string.IsNullOrWhiteSpace(key)) continue;
            var policy = IpWhitelistPolicy.Parse(entries);
            // 仅注册至少含一条有效规则的策略，避免空配置误启用拦截。
            if (policy.HasRules) result[key.Trim()] = policy;
        }

        return result;
    }

    public IpWhitelistPolicy? GetPolicy(params string[] candidateKeys)
    {
        foreach (var key in candidateKeys)
        {
            if (!string.IsNullOrWhiteSpace(key) && _policies.TryGetValue(key.Trim(), out var policy))
            {
                return policy;
            }
        }

        return null;
    }
}
