using System.Text.Json.Serialization;

namespace Graduate.Leave.Adapter.Models;

/// <summary>
/// 返回学校毕业生离校系统的响应（与原 GetLibUsersLX.asmx/GetUserInFoLX 输出结构一致）。
/// <para>正常分支 msg 含 stuNumber/stuName/agreedLX/reason；异常分支 msg 含 stuNumber/stuName/stuClass/reason。</para>
/// </summary>
public sealed record LeaveAdapterResponse(
    [property: JsonPropertyName("result")] string Result,
    [property: JsonPropertyName("msg")] LeaveAdapterMsg Msg);

/// <summary>响应中的 msg 负载；按场景省略不适用字段。</summary>
public sealed record LeaveAdapterMsg(
    [property: JsonPropertyName("stuName")]
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? StuName = null,
    [property: JsonPropertyName("stuNumber")]
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? StuNumber = null,
    [property: JsonPropertyName("stuClass")]
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? StuClass = null,
    [property: JsonPropertyName("agreedLX")]
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? AgreedLx = null,
    [property: JsonPropertyName("reason")]
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Reason = null)
{
    /// <summary>异常/非法访问时的 msg。</summary>
    public static LeaveAdapterMsg Error(string reason, string stuNumber = "", string stuName = "", string stuClass = "")
        => new(StuName: stuName, StuNumber: stuNumber, StuClass: stuClass, Reason: reason);
}
