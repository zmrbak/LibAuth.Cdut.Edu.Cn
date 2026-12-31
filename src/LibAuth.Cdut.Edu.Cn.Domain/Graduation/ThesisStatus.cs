namespace LibAuth.Cdut.Edu.Cn.Domain.Graduation;

/// <summary>
/// 论文系统 <c>paperSubmitStatus</c> 状态常量与离校审核判定。
/// <para>仅「已审核」允许离校；其余状态（无人、未提交、已提交未审核、无上传论文权限、未知或查询失败）均不通过。</para>
/// </summary>
public static class ThesisStatus
{
    public const string Approved = "已审核";
    public const string SubmittedPendingReview = "已提交未审核";
    public const string NotSubmitted = "未提交";
    public const string NoRecord = "无人";
    public const string NoUploadPermission = "无上传论文权限";

    /// <summary>是否达到离校论文要求（仅「已审核」为 true）。</summary>
    public static bool IsApproved(string? status) => status == Approved;
}
