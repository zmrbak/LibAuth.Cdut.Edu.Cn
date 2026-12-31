namespace LibAuth.Cdut.Edu.Cn.Application.Readers;

/// <summary>
/// 论文系统 <c>/api/studentInfo.htm</c> 返回的学生论文提交情况。
/// <para>字段按接口 JSON 属性命名（Web camelCase 策略自动匹配）。</para>
/// </summary>
public sealed class ThesisInfoDto
{
    /// <summary>论文系统学号/读者编号。</summary>
    public string? PstuNumber { get; set; }

    /// <summary>论文系统查询是否成功。</summary>
    public bool Success { get; set; }

    /// <summary>论文提交状态（如 无人、未提交、已提交未审核、无上传论文权限、已审核）。</summary>
    public string? PaperSubmitStatus { get; set; }

    /// <summary>论文系统中的学生姓名（查无记录时为空）。</summary>
    public string? PstuZhName { get; set; }
}
