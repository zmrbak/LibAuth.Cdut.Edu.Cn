namespace LibAuth.Cdut.Edu.Cn.Domain.Graduation;

/// <summary>
/// 离校审核判定结果。
/// </summary>
/// <param name="IsApproved">是否通过离校审核。</param>
/// <param name="Reason">不通过原因 / 状态说明。</param>
/// <param name="StuNumber">读者借书证号（未检索到时为空）。</param>
/// <param name="StuName">读者姓名（未检索到时为空）。</param>
/// <param name="StuClass">读者级别（未检索到时为空）。</param>
public sealed record GraduationCheckResult(
    bool IsApproved,
    string Reason,
    string StuNumber = "",
    string StuName = "",
    string StuClass = "");
