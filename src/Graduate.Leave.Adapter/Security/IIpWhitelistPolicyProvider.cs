namespace Graduate.Leave.Adapter.Security;

/// <summary>按策略键提供已解析的 IP 白名单策略。</summary>
public interface IIpWhitelistPolicyProvider
{
    /// <summary>按候选键顺序查找首个已配置的策略；均未配置时返回 null（放行）。</summary>
    IpWhitelistPolicy? GetPolicy(params string[] candidateKeys);
}
