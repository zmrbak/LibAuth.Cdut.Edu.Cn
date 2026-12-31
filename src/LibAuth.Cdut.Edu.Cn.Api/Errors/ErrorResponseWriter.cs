using System.Text.Encodings.Web;
using System.Text.Json;
using LibAuth.Cdut.Edu.Cn.Application.Common;
using LibAuth.Cdut.Edu.Cn.Application.YunTu;

namespace LibAuth.Cdut.Edu.Cn.Api.Errors;

/// <summary>
/// 将 <see cref="ErrorResponse"/> 写入 HTTP 响应。
/// <para>
/// 根据请求路径选择错误响应格式：
/// <list type="bullet">
///   <item><description><c>/YunTu</c>、<c>/Graduation</c>、<c>/Reader</c> 前缀：统一格式 <c>{ code, msg, data:null }</c>；</description></item>
///   <item><description>其他路径：LSP 格式 <c>{ success:false, errCode, message, data:null }</c>。</description></item>
/// </list>
/// </para>
/// </summary>
public static class ErrorResponseWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static async Task WriteAsync(HttpContext context, ErrorResponse error)
    {
        context.Response.StatusCode = error.StatusCode;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsJsonAsync(BuildBody(context.Request.Path, error), JsonOptions);
    }

    /// <summary>按请求路径构造统一格式的错误响应体（云图 / LSP）。</summary>
    public static object BuildBody(PathString path, ErrorResponse error)
        => IsYunTuFormat(path)
            ? new ApiResponse<object?>(error.ErrorCode, error.Message, null)
            : new LibspResponse<object?>(false, error.ErrorCode, error.Message, null);

    private static bool IsYunTuFormat(PathString path)
        => path.StartsWithSegments("/YunTu", StringComparison.OrdinalIgnoreCase)
           || path.StartsWithSegments("/Graduation", StringComparison.OrdinalIgnoreCase)
           || path.StartsWithSegments("/Reader", StringComparison.OrdinalIgnoreCase);
}
