namespace Graduate.Leave.Adapter.Configuration;

/// <summary>IP 白名单配置（对应 appsettings 的 <c>IpWhitelist</c> 节点）。</summary>
public sealed class IpWhitelistOptions
{
    public const string SectionName = "IpWhitelist";

    /// <summary>策略键（控制器名）-> 允许的 IP 规则列表，支持精确 IP/CIDR/通配符/区间/IPv6。</summary>
    public Dictionary<string, string[]> Policies { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
