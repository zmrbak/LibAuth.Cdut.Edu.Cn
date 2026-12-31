using LibAuth.Cdut.Edu.Cn.Domain.Security;

namespace LibAuth.Cdut.Edu.Cn.Application.Security;

/// <summary>
/// 根据策略键获取已解析的 IP 白名单策略。
/// </summary>
public interface IIpWhitelistPolicyProvider
{
    /// <summary>按候选键顺序查找首个已配置的策略；均未配置时返回 null（表示不启用过滤）。</summary>
    IpWhitelistPolicy? GetPolicy(params string[] candidateKeys);
}
