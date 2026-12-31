namespace LibAuth.Cdut.Edu.Cn.Domain.CdutCas;

/// <summary>回调地址值对象：封装 URL 解析，供回调主机白名单规则使用。</summary>
public sealed class CallbackUrl
{
    private CallbackUrl(string value, string host)
    {
        Value = value;
        Host = host;
    }

    public string Value { get; }

    public string Host { get; }

    /// <summary>解析回调地址；非法地址返回 null，避免抛 <see cref="UriFormatException"/>。</summary>
    public static CallbackUrl? FromDecoded(string decodedUrl)
        => Uri.TryCreate(decodedUrl, UriKind.Absolute, out var uri)
            ? new CallbackUrl(decodedUrl, uri.Host)
            : null;
}

/// <summary>回调主机白名单规则（领域服务）：仅比较 Host，大小写不敏感。</summary>
public sealed class CallbackHostPolicy
{
    public bool IsAllowed(CallbackUrl? url, IEnumerable<string> allowedHosts)
        => url is not null && allowedHosts.Any(host => string.Equals(host, url.Host, StringComparison.OrdinalIgnoreCase));
}
