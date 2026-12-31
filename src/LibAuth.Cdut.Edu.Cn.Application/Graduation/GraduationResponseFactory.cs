using LibAuth.Cdut.Edu.Cn.Application.Common;
using LibAuth.Cdut.Edu.Cn.Domain.Graduation;

namespace LibAuth.Cdut.Edu.Cn.Application.Graduation;

/// <summary>离校审核统一响应构造：成功 msg 为「正常」，失败 msg 为原因，data 仅含读者信息与审核结论。</summary>
internal static class GraduationResponseFactory
{
    public static ApiResponse<GraduationCheckDto> Succeed(GraduationCheckDto detail)
        => new(GraduationResponseCodes.Success, GraduationResponseCodes.SuccessMessage, detail);

    public static ApiResponse<GraduationCheckDto> Fail(string reason, GraduationCheckDto detail)
        => new(GraduationResponseCodes.Failure, reason, detail);

    public static ApiResponse<GraduationCheckDto> ServiceFailure()
        => Fail(GraduationMessages.ServiceFailure, new GraduationCheckDto(Approved: false));

    public static ApiResponse<GraduationCheckDto> FromDecision(GraduationCheckResult decision, string readerId)
    {
        var detail = new GraduationCheckDto(
            Name: decision.StuName,
            ReaderId: readerId,
            ReaderType: decision.StuClass,
            Approved: decision.IsApproved);
        return decision.IsApproved ? Succeed(detail) : Fail(decision.Reason, detail);
    }

    public static GraduationCheckDto Detail(string name, string readerId, string readerType, bool approved)
        => new(Name: name, ReaderId: readerId, ReaderType: readerType, Approved: approved);
}
