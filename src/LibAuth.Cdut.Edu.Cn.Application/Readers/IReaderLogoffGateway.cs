using System.Text.Json.Serialization;

namespace LibAuth.Cdut.Edu.Cn.Application.Readers;

/// <summary>
/// LSP 离校注销读者证网关端口（对应 <c>POST /open/logoff2</c>，文档 6.3）。
/// </summary>
public interface IReaderLogoffGateway
{
    /// <summary>
    /// 查询或执行读者证注销。
    /// </summary>
    /// <param name="redrflag">操作代码："0" 查询可否注销；"1" 检查并执行注销。</param>
    /// <param name="primaryId">读者账号。</param>
    /// <param name="libCode">图书馆代码（来自 basicinfo 响应）。</param>
    Task<ReaderLogoffResult> LogoffAsync(
        string redrflag,
        string primaryId,
        string? libCode = null,
        CancellationToken cancellationToken = default);
}

/// <summary>LSP <c>/open/logoff2</c> 的业务结果。</summary>
public sealed record ReaderLogoffResult(
    bool Success,
    int ErrorCode,
    string? Message,
    ReaderLogoffData? Data);

/// <summary>注销接口的 data 负载（文档 6.3）。</summary>
public sealed class ReaderLogoffData
{
    /// <summary>成功标志："0" 成功；"1" 失败。</summary>
    [JsonPropertyName("retflag")]
    public string? Retflag { get; set; }

    /// <summary>提示代码：01 可以注销；02 注销成功；11/12/13/14/15/1314 各类失败。</summary>
    [JsonPropertyName("message")]
    public string? Message { get; set; }
}
