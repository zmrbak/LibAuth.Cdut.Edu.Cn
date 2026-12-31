namespace LibAuth.Cdut.Edu.Cn.Domain.Graduation;

/// <summary>
/// LSP 离校注销读者证（<c>POST /open/logoff2</c>）返回码解释规则。
/// <para>
/// 文档 6.3：<c>data.retflag</c>（"0" 成功 / "1" 失败）与 <c>data.message</c>：
/// 成功提示 01 可以注销、02 注销成功；失败提示 11 读者信息不存在、12 读者已注销、
/// 13 读者有欠款未处理、14 读者有在借图书未还、15 参数不正确、1314 欠款且在借。
/// </para>
/// </summary>
public static class ReaderLogoffRules
{
    public const string FlagSuccess = "0";
    public const string FlagFailure = "1";

    public const string MsgCanLogOff = "01";
    public const string MsgLogOffSuccess = "02";
    public const string MsgReaderNotFound = "11";
    public const string MsgAlreadyLoggedOff = "12";
    public const string MsgHasArrears = "13";
    public const string MsgHasLoans = "14";
    public const string MsgInvalidParams = "15";
    public const string MsgHasArrearsAndLoans = "1314";

    /// <summary>请求操作代码：0 查询读者是否可以注销；1 检查并执行注销。</summary>
    public const string RedrflagQuery = "0";
    public const string RedrflagExecute = "1";

    /// <summary>根据 retflag/message 判断注销是否成功，失败时返回对应原因。</summary>
    public static (bool Ok, string? FailureReason) Interpret(string? retflag, string? message)
    {
        var flag = (retflag ?? string.Empty).Trim();
        var msg = (message ?? string.Empty).Trim();

        if (flag == FlagSuccess)
        {
            return (true, null);
        }

        var reason = msg switch
        {
            MsgReaderNotFound => "读者信息不存在",
            MsgAlreadyLoggedOff => "读者已注销",
            MsgHasArrears => "读者有欠款未处理",
            MsgHasLoans => "读者有在借图书未还",
            MsgInvalidParams => "注销参数不正确",
            MsgHasArrearsAndLoans => "读者有欠款未处理且有在借图书未还",
            _ => "读者证注销失败",
        };

        return (false, reason);
    }
}
