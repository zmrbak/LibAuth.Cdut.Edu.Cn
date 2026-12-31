using System.Text.Json.Serialization;

namespace LibAuth.Cdut.Edu.Cn.Application.Common;

/// <summary>统一业务响应码（0 正常，非 0 失败）。</summary>
public static class ApiResponseCodes
{
    public const int Success = 0;
    public const int Failure = 1;
    public const string SuccessMessage = "正常";
}

/// <summary>
/// 项目统一业务响应包装（{ "code": 0, "msg": "正常", "data": { ... } }）。
/// <para>
/// 云图读者查询、毕业离校审核及统一错误响应均使用此形状；
/// 调用方根据 <c>code</c> 判断业务成败，HTTP 状态码 200 不代表业务一定成功。
/// </para>
/// </summary>
/// <typeparam name="T">业务数据类型。</typeparam>
/// <param name="Code">业务码：0 正常；非 0 表示业务失败/异常。</param>
/// <param name="Msg">业务提示信息。</param>
/// <param name="Data">业务数据；未查询或失败时通常为 null。</param>
public sealed record ApiResponse<T>(
    [property: JsonPropertyName("code")] int Code,
    [property: JsonPropertyName("msg")] string? Msg,
    [property: JsonPropertyName("data")] T? Data);
