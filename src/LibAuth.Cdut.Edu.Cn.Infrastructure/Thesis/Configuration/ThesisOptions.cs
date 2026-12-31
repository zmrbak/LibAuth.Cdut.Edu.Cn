namespace LibAuth.Cdut.Edu.Cn.Infrastructure.Thesis.Configuration;

/// <summary>
/// 论文系统连接配置（对应 <c>appsettings.json</c> 的 <c>Thesis</c> 节点）。
/// <para>论文系统为内网自签名 HTTPS 服务，且要求每次实时查询，故不使用 LSP 的缓存与认证通道。</para>
/// </summary>
public sealed class ThesisOptions
{
    public const string SectionName = "Thesis";

    /// <summary>论文系统基础地址。</summary>
    public string BaseUrl { get; set; } = "https://192.168.250.135";

    /// <summary>是否忽略内网自签名证书校验，默认 true。</summary>
    public bool IgnoreCertificateErrors { get; set; } = true;

    /// <summary>请求超时秒数，默认 10。</summary>
    public int TimeoutSeconds { get; set; } = 10;
}
