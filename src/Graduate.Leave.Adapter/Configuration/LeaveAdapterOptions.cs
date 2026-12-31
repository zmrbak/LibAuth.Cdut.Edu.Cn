namespace Graduate.Leave.Adapter.Configuration;

/// <summary>离校适配器配置（对应 appsettings 的 <c>LeaveAdapter</c> 节点）。</summary>
public sealed class LeaveAdapterOptions
{
    public const string SectionName = "LeaveAdapter";

    /// <summary>下游 LibAuth.Cdut.Edu.Cn.Api 基地址（提供 /Graduation）。</summary>
    public string GraduationBaseUrl { get; set; } = string.Empty;

    /// <summary>学校离校系统请求密钥（对应 n3）。</summary>
    public string ApiKey { get; set; } = string.Empty;
}
