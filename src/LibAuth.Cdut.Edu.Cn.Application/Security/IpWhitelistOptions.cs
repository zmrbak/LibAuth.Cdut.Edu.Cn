namespace LibAuth.Cdut.Edu.Cn.Application.Security;

/// <summary>
/// IP 白名单配置（对应 appsettings 的 <c>IpWhitelist</c> 节点）。
/// <para>
/// <see cref="Policies"/> 以“控制器名”或“控制器名/Action名”（也可由特性显式指定策略名）为键，
/// 值为允许访问的 IP 列表。只有存在对应策略配置时，标注了特性的控制器或接口才会启用过滤。
/// </para>
/// </summary>
public sealed class IpWhitelistOptions
{
    public const string SectionName = "IpWhitelist";

    /// <summary>默认转发头优先级（X-Real-IP → REMOTE-HOST → X-Forwarded-For）。</summary>
    public static readonly string[] DefaultTrustedForwardedHeaders =
        ["X-Real-IP", "REMOTE-HOST", "X-Forwarded-For"];

    /// <summary>
    /// 是否信任反向代理写入的转发头。
    /// <para>
    /// 部署在 Nginx 后时设为 true，并确保应用仅监听本机（如 <c>127.0.0.1:5002</c>），
    /// 使客户端无法绕过 Nginx 直接伪造这些头。
    /// </para>
    /// </summary>
    public bool TrustForwardedHeaders { get; set; } = true;

    /// <summary>
    /// 提取真实客户端 IP 时依次尝试的请求头（大小写不敏感）。
    /// <para>
    /// 默认顺序匹配该项目的 Nginx 配置：
    /// <c>X-Real-IP</c>（$remote_addr，最可信）→ <c>REMOTE-HOST</c>（$remote_addr）
    /// → <c>X-Forwarded-For</c>（$proxy_add_x_forwarded_for，取末尾由 Nginx 追加的地址）。
    /// </para>
    /// </summary>
    public string[] TrustedForwardedHeaders { get; set; } = DefaultTrustedForwardedHeaders;

    /// <summary>策略键 -> 允许的 IP 规则列表。</summary>
    public Dictionary<string, string[]> Policies { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
