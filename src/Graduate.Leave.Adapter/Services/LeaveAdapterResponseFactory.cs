using Graduate.Leave.Adapter.Models;

namespace Graduate.Leave.Adapter.Services;

/// <summary>构造返回学校离校系统的 ASMX 响应（统一文案与下游响应映射）。</summary>
public static class LeaveAdapterResponseFactory
{
    public const string ResultOk = "连接正常";
    public const string ResultParamError = "连接失败，参数异常";
    public const string ResultIpForbidden = "连接失败，IP非法访问";
    public const string ResultConnectionFailed = "连接失败";
    public const string IllegalCharsReason = "error:请勿输入非法字符";
    private const string DataErrorReason = "error:数据异常";
    private const string ApprovedReason = "已办自助离校";

    public static LeaveAdapterResponse ParamError()
        => new(ResultParamError, LeaveAdapterMsg.Error(IllegalCharsReason));

    public static LeaveAdapterResponse IpForbidden()
        => new(ResultIpForbidden, LeaveAdapterMsg.Error(IllegalCharsReason));

    public static LeaveAdapterResponse ConnectionFailed()
        => new(ResultConnectionFailed, LeaveAdapterMsg.Error(DataErrorReason));

    /// <summary>把下游 /Graduation 的响应映射为原 ASMX 格式。</summary>
    public static LeaveAdapterResponse FromDownstream(
        GraduationDownstreamResponse? downstream, string studentNumber)
    {
        if (downstream is null)
        {
            return ConnectionFailed();
        }

        var data = downstream.Data;
        var approved = downstream.Code == 0 && data?.Approved == true;
        var stuNumber = string.IsNullOrWhiteSpace(data?.ReaderId) ? studentNumber : data.ReaderId;
        var stuName = data?.Name ?? string.Empty;
        // 审核通过时 reason 沿用原 ASMX 的「已办自助离校」；不通过时透传下游失败原因。
        var reason = approved ? ApprovedReason : downstream.Msg ?? DataErrorReason;

        return new LeaveAdapterResponse(
            ResultOk,
            new LeaveAdapterMsg(
                StuName: stuName,
                StuNumber: stuNumber,
                AgreedLx: approved ? "1" : "0",
                Reason: reason));
    }
}
