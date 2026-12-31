namespace LibAuth.Cdut.Edu.Cn.Domain.Graduation;

/// <summary>
/// 论文系统 <c>/api/studentInfo.htm</c> 返回的论文提交信息，供离校审核做状态与身份一致性校验。
/// </summary>
/// <param name="PaperSubmitStatus">论文提交状态（如「已审核」「未提交」「无人」）。</param>
/// <param name="PstuNumber">论文系统学号/读者编号。</param>
/// <param name="PstuZhName">论文系统中的学生姓名。</param>
public sealed record ThesisSubmission(
    string? PaperSubmitStatus,
    string? PstuNumber = null,
    string? PstuZhName = null)
{
    /// <summary>是否达到离校论文要求（仅「已审核」为 true）。</summary>
    public bool IsApproved => ThesisStatus.IsApproved(PaperSubmitStatus);

    /// <summary>论文系统学号与读者学工号是否不一致（学号为空时不判定，避免无记录状态噪音）。</summary>
    public bool IsNumberMismatch(string stuNumber)
        => !string.IsNullOrWhiteSpace(PstuNumber) &&
           !string.Equals(PstuNumber.Trim(), stuNumber, StringComparison.Ordinal);

    /// <summary>论文系统姓名与读者姓名是否不一致（姓名为空时不判定）。</summary>
    public bool IsNameMismatch(string name)
        => !string.IsNullOrWhiteSpace(PstuZhName) &&
           !string.Equals(PstuZhName.Trim(), name, StringComparison.Ordinal);

    /// <summary>论文系统返回的学工号与姓名是否与读者匹配。</summary>
    public bool IsIdentityMatch(string stuNumber, string name)
        => !IsNumberMismatch(stuNumber) && !IsNameMismatch(name);
}
