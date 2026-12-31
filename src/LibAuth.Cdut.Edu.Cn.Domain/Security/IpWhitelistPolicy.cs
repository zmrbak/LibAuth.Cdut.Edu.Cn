using System.Net;

namespace LibAuth.Cdut.Edu.Cn.Domain.Security;

/// <summary>
/// 针对单个控制器/接口的一组 IP 白名单规则。
/// <para>配置项可按逗号、分号、换行分隔多条规则，例如
/// <c>"202.115.133.0/24, 192.168.250.*, 10.0.0.1-10.0.0.20"</c>。</para>
/// </summary>
public sealed class IpWhitelistPolicy
{
    private static readonly char[] Separators = [',', ';', '\r', '\n'];

    private readonly IReadOnlyList<IpAddressRule> _rules;

    private IpWhitelistPolicy(IReadOnlyList<IpAddressRule> rules) => _rules = rules;

    /// <summary>从配置项解析策略；忽略空白与非法条目。</summary>
    public static IpWhitelistPolicy Parse(IEnumerable<string?> entries)
    {
        var rules = new List<IpAddressRule>();
        foreach (var entry in entries)
        {
            if (string.IsNullOrWhiteSpace(entry))
            {
                continue;
            }

            foreach (var token in entry.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
            {
                if (IpAddressRule.TryParse(token, out var rule))
                {
                    rules.Add(rule!);
                }
            }
        }

        return new IpWhitelistPolicy(rules);
    }

    /// <summary>是否存在至少一条有效规则。</summary>
    public bool HasRules => _rules.Count > 0;

    /// <summary>给定 IP 文本是否允许访问；空规则时视为不启用（放行）。</summary>
    public bool IsAllowed(string? ipText)
    {
        if (!HasRules || !IpAddressRule.TryNormalize(ipText, out var address))
        {
            return !HasRules;
        }

        return IsAllowed(address!);
    }

    /// <summary>给定 IP 地址是否允许访问。</summary>
    public bool IsAllowed(IPAddress address)
    {
        if (!HasRules)
        {
            return true;
        }

        var normalized = IpAddressRule.Normalize(address);
        return _rules.Any(rule => rule.IsMatch(normalized));
    }
}
