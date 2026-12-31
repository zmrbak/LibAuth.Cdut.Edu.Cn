using System.Text;

namespace LibAuth.Cdut.Edu.Cn.Domain.Graduation;

/// <summary>
/// 离校审核纯领域规则：欠书/欠赔款与读者姓名一致性。
/// <para>论文提交由 <see cref="ThesisCheckRules"/> 单独做四阶段短路判定，本类不访问数据库。</para>
/// </summary>
public static class GraduationCheckRules
{
    /// <summary>按学工号在 LSP 未检索到读者信息时的原因。</summary>
    public const string ReaderNotFoundReason = "LSP 中未检索到学工号";

    /// <summary>读者库姓名与调用方提供姓名不一致时的原因。</summary>
    public const string NameMismatchReason = "姓名、学工号不一致。";

    /// <summary>根据读者库记录与请求姓名计算审核结论。</summary>
    public static GraduationCheckResult Evaluate(GraduationReader? reader, string name)
    {
        if (reader is null)
        {
            return new GraduationCheckResult(false, ReaderNotFoundReason);
        }

        var isApproved = reader.BookMoney + reader.BookCount == 0;

        var status = new StringBuilder();
        if (reader.BookCount != 0)
        {
            status.Append($"有{reader.BookCount}本书未归还。");
        }

        if (reader.BookMoney != 0)
        {
            status.Append($"欠赔款{reader.BookMoney}元。");
        }

        if (!string.Equals(reader.StuName, name, StringComparison.Ordinal))
        {
            isApproved = false;
            status.Append(NameMismatchReason);
        }

        return new GraduationCheckResult(
            isApproved,
            status.ToString(),
            reader.StuNumber,
            reader.StuName,
            reader.StuClass);
    }
}
