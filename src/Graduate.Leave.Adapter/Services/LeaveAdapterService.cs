using Graduate.Leave.Adapter.Models;

namespace Graduate.Leave.Adapter.Services;

/// <summary>
/// 毕业生离校适配器编排：校验请求 → 调用下游 /Graduation → 把结果映射为原 ASMX 响应
/// （来源 IP 白名单由 <see cref="Filters.IpWhitelistAttribute"/> 负责）。
/// </summary>
public sealed class LeaveAdapterService(
    IGraduationDownstream downstream,
    AdapterRequestValidator validator)
{
    /// <param name="studentNumber">学工号（原 n1）。</param>
    /// <param name="studentName">姓名（原 n2）。</param>
    /// <param name="key">请求密钥（原 n3）。</param>
    /// <param name="leaveMode">离校模式：1 正常离校、2 非正常离校（原 n4）。</param>
    public async Task<LeaveAdapterResponse> HandleAsync(
        string? studentNumber, string? studentName, string? key, string? leaveMode,
        bool useCache = true, CancellationToken cancellationToken = default)
    {
        // 仅校验 Adapter 专属的密钥与离校模式；学工号/姓名等参数长度由上游 /Graduation 校验，这里直接透传。
        var mode = validator.Validate(key, leaveMode);
        if (mode is null)
        {
            return LeaveAdapterResponseFactory.ParamError();
        }

        // 学校老系统可能把中文姓名以 \xNN 字节转义传入，先按 UTF-8 还原再透传下游。
        var decodedStudentNumber = HexEscapeDecoder.Decode(studentNumber);
        var decodedStudentName = HexEscapeDecoder.Decode(studentName);
        var downstreamResponse = await downstream.PostGraduationAsync(
            decodedStudentNumber, decodedStudentName, mode, useCache, cancellationToken);
        return LeaveAdapterResponseFactory.FromDownstream(downstreamResponse, decodedStudentNumber);
    }
}
