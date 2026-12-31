using Microsoft.Extensions.Options;
using LibAuth.Cdut.Edu.Cn.Domain.Security;

namespace LibAuth.Cdut.Edu.Cn.Application.Security;

/// <summary>
/// 启动时将 <see cref="IpWhitelistOptions"/> 预解析为 <see cref="IpWhitelistPolicy"/> 并缓存，
/// 避免每次请求重复解析 IP 规则。
/// </summary>
public sealed class IpWhitelistPolicyProvider : IIpWhitelistPolicyProvider
{
    private readonly Dictionary<string, IpWhitelistPolicy> _policies;

    public IpWhitelistPolicyProvider(IOptions<IpWhitelistOptions> options)
    {
        var configured = options.Value.Policies ?? new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        _policies = new Dictionary<string, IpWhitelistPolicy>(StringComparer.OrdinalIgnoreCase);

        foreach (var (key, entries) in configured)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                continue;
            }

            var policy = IpWhitelistPolicy.Parse(entries);
            // 仅当配置了至少一条有效 IP 规则时才注册，避免空配置误启用拦截。
            if (policy.HasRules)
            {
                _policies[key.Trim()] = policy;
            }
        }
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
