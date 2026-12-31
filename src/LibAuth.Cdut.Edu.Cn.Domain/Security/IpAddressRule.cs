using System.Net;
using System.Net.Sockets;
using LibAuth.Cdut.Edu.Cn.Domain.Common;

namespace LibAuth.Cdut.Edu.Cn.Domain.Security;

/// <summary>
/// 单条 IP 匹配规则，支持多种写法：
/// <list type="bullet">
///   <item><description>精确地址：<c>192.168.1.1</c>、<c>::1</c></description></item>
///   <item><description>CIDR 网段：<c>202.115.133.0/24</c>、<c>2001:db8::/32</c></description></item>
///   <item><description>IPv4 通配符：<c>202.115.133.*</c>、<c>192.168.*.*</c></description></item>
///   <item><description>IPv4 区间：<c>192.168.1.10-192.168.1.20</c></description></item>
///   <item><description>IPv4 映射的 IPv6（<c>::ffff:192.168.1.1</c>）自动归一化为 IPv4。</description></item>
/// </list>
/// </summary>
public sealed class IpAddressRule
{
    private enum RuleKind { Single, Cidr, Wildcard, Range }

    private readonly RuleKind _kind;
    private IPAddress _address = null!;
    private IPAddress _rangeStart = null!;
    private uint _rangeEnd;
    private uint _mask;
    private uint _network;
    private byte[]? _ipv6Prefix;
    private int _ipv6PrefixLength;

    private IpAddressRule(RuleKind kind)
    {
        _kind = kind;
    }

    /// <summary>解析单条规则；规则非法时返回 false。</summary>
    public static bool TryParse(string? text, out IpAddressRule? rule)
    {
        rule = null;
        var value = text?.Trim();
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        if (value.Contains('-'))
        {
            return TryParseRange(value, out rule);
        }

        if (value.Contains('*'))
        {
            return TryParseWildcard(value, out rule);
        }

        if (value.Contains('/'))
        {
            return TryParseCidr(value, out rule);
        }

        if (TryNormalize(value, out var address))
        {
            rule = new IpAddressRule(RuleKind.Single) { _address = address! };
            return true;
        }

        return false;
    }

    /// <summary>解析单条规则；规则非法时抛出 <see cref="DomainException"/>。</summary>
    public static IpAddressRule Parse(string? text) =>
        TryParse(text, out var rule)
            ? rule!
            : throw new DomainException($"非法的 IP 白名单规则：{text}");

    /// <summary>判断给定 IP 是否命中本规则。</summary>
    public bool IsMatch(IPAddress address)
    {
        var candidate = Normalize(address);

        return _kind switch
        {
            RuleKind.Single => candidate.Equals(_address),
            RuleKind.Cidr => candidate.AddressFamily == AddressFamily.InterNetwork
                ? (ToUInt32(candidate) & _mask) == _network
                : MatchIpv6Prefix(candidate),
            RuleKind.Wildcard => candidate.AddressFamily == AddressFamily.InterNetwork
                && (ToUInt32(candidate) & _mask) == _network,
            RuleKind.Range => candidate.AddressFamily == AddressFamily.InterNetwork
                && ToUInt32(candidate) >= ToUInt32(_rangeStart)
                && ToUInt32(candidate) <= _rangeEnd,
            _ => false
        };
    }

    /// <summary>将 IPv4 映射的 IPv6 归一化为 IPv4。</summary>
    public static IPAddress Normalize(IPAddress address) =>
        address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;

    /// <summary>解析并归一化 IP 文本（不支持端口或通配符）。</summary>
    public static bool TryNormalize(string? text, out IPAddress? address)
    {
        address = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        if (!IPAddress.TryParse(text.Trim(), out var parsed))
        {
            return false;
        }

        address = Normalize(parsed);
        return true;
    }

    private static bool TryParseRange(string value, out IpAddressRule? rule)
    {
        rule = null;
        var parts = value.Split('-', 2);
        if (parts.Length != 2
            || !TryNormalize(parts[0], out var start)
            || !TryNormalize(parts[1], out var end)
            || start!.AddressFamily != AddressFamily.InterNetwork
            || end!.AddressFamily != AddressFamily.InterNetwork
            || ToUInt32(start) > ToUInt32(end))
        {
            return false;
        }

        rule = new IpAddressRule(RuleKind.Range)
        {
            _rangeStart = start,
            _rangeEnd = ToUInt32(end)
        };
        return true;
    }

    private static bool TryParseWildcard(string value, out IpAddressRule? rule)
    {
        rule = null;
        var segments = value.Split('.');
        if (segments.Length != 4)
        {
            return false;
        }

        uint mask = 0;
        uint network = 0;
        foreach (var segment in segments)
        {
            mask <<= 8;
            network <<= 8;
            if (segment == "*")
            {
                continue;
            }

            if (!byte.TryParse(segment, out var part))
            {
                return false;
            }

            mask |= 0xFF;
            network |= part;
        }

        rule = new IpAddressRule(RuleKind.Wildcard) { _mask = mask, _network = network };
        return true;
    }

    private static bool TryParseCidr(string value, out IpAddressRule? rule)
    {
        rule = null;
        var parts = value.Split('/', 2);
        if (parts.Length != 2
            || !TryNormalize(parts[0], out var baseAddress)
            || !int.TryParse(parts[1], out var prefix))
        {
            return false;
        }

        if (baseAddress!.AddressFamily == AddressFamily.InterNetwork)
        {
            if (prefix < 0 || prefix > 32)
            {
                return false;
            }

            var mask = prefix == 0 ? 0u : 0xFFFFFFFFu << (32 - prefix);
            rule = new IpAddressRule(RuleKind.Cidr)
            {
                _mask = mask,
                _network = ToUInt32(baseAddress) & mask
            };
            return true;
        }

        if (prefix < 0 || prefix > 128)
        {
            return false;
        }

        rule = new IpAddressRule(RuleKind.Cidr)
        {
            _address = baseAddress,
            _ipv6Prefix = baseAddress.GetAddressBytes(),
            _ipv6PrefixLength = prefix
        };
        return true;
    }

    private bool MatchIpv6Prefix(IPAddress candidate)
    {
        if (candidate.AddressFamily != AddressFamily.InterNetworkV6 || _ipv6Prefix is null)
        {
            return false;
        }

        var bytes = candidate.GetAddressBytes();
        var wholeBytes = _ipv6PrefixLength / 8;
        for (var i = 0; i < wholeBytes; i++)
        {
            if (bytes[i] != _ipv6Prefix[i])
            {
                return false;
            }
        }

        var remainingBits = _ipv6PrefixLength % 8;
        if (remainingBits == 0)
        {
            return true;
        }

        var mask = (byte)(0xFF << (8 - remainingBits));
        return (bytes[wholeBytes] & mask) == (_ipv6Prefix[wholeBytes] & mask);
    }

    private static uint ToUInt32(IPAddress address)
    {
        var bytes = address.GetAddressBytes();
        return ((uint)bytes[0] << 24) | ((uint)bytes[1] << 16) | ((uint)bytes[2] << 8) | bytes[3];
    }
}
