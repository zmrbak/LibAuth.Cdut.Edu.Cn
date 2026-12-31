namespace LibAuth.Cdut.Edu.Cn.Domain.Graduation;

/// <summary>
/// 论文系统四阶段短路判定（仅「博硕士研究生」适用）：
/// 查不到人 → 姓名不匹配 → 非「已审核」→ 通过；返回首个失败原因，全部通过返回 null。
/// </summary>
public static class ThesisCheckRules
{
    /// <summary>论文系统调用故障时的原因。</summary>
    public const string QueryFailedReason = "论文系统查询异常，请稍后重试";

    /// <summary>按顺序判定论文系统返回结果，命中即返回失败原因；正常返回 null。</summary>
    /// <param name="thesis">论文系统返回信息；查询故障传 null。</param>
    /// <param name="name">调用方提供的姓名（与读者库姓名已一致）。</param>
    /// <param name="readerId">读者学工号，用于「查无此人」提示。</param>
    public static string? FirstFailure(ThesisSubmission? thesis, string name, string readerId)
    {
        // 1. 查不到人：调用故障或论文系统查无该学生。
        if (thesis is null || string.IsNullOrWhiteSpace(thesis.PaperSubmitStatus))
        {
            return QueryFailedReason;
        }

        if (thesis.PaperSubmitStatus == ThesisStatus.NoRecord)
        {
            return $"论文系统中未找到 {name}({readerId}) 的信息";
        }

        // 2. 查到了，但姓名不匹配。
        if (thesis.IsNameMismatch(name))
        {
            return $"论文系统姓名({thesis.PstuZhName!.Trim()})与姓名({name})不一致。";
        }

        // 3. 查到了，但不是「已审核」。
        if (!ThesisStatus.IsApproved(thesis.PaperSubmitStatus))
        {
            return $"论文提交状态：{thesis.PaperSubmitStatus}（须已审核）";
        }

        // 4. 正常。
        return null;
    }
}
