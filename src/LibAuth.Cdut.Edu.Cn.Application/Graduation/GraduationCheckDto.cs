using System.Text.Json.Serialization;
using LibAuth.Cdut.Edu.Cn.Application.Readers;

namespace LibAuth.Cdut.Edu.Cn.Application.Graduation;

/// <summary>离校审核响应业务码（与云图协议一致：0 正常，非 0 失败）。</summary>
public static class GraduationResponseCodes
{
    public const int Success = 0;
    public const int Failure = 1;
    public const string SuccessMessage = "正常";
}

/// <summary>离校审核统一原因文案，作为响应 <c>msg</c> 或校验错误消息。</summary>
public static class GraduationMessages
{
    public const string InvalidParams = "参数不足或参数异常";
    public const string ServiceFailure = "LSP 服务连接或处理失败";
}

/// <summary>
/// 离校审核响应 data 负载，作为统一响应 <c>ApiResponse&lt;GraduationCheckDto&gt;</c> 的 data。
/// <para>承载读者信息、审核结论及扩展字段（含论文提交状态）；原因由外层 <c>msg</c> 统一承载，避免重复。</para>
/// </summary>
public sealed record GraduationCheckDto(
    [property: JsonPropertyName("name")] string Name = "",
    [property: JsonPropertyName("readerId")] string ReaderId = "",
    [property: JsonPropertyName("readerType")] string ReaderType = "",
    [property: JsonPropertyName("approved")] bool Approved = false,
    [property: JsonPropertyName("logoffStatus")]
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? LogoffStatus = null,
    [property: JsonPropertyName("extendFields")]
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<ExtendFieldItem>? ExtendFields = null);
