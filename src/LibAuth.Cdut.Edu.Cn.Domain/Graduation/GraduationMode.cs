using LibAuth.Cdut.Edu.Cn.Domain.Common;

namespace LibAuth.Cdut.Edu.Cn.Domain.Graduation;

/// <summary>
/// 离校审核模式值对象，对应旧 WebService 的第 4 个参数 n4，仅两种取值。
/// <para>
/// <list type="bullet">
///   <item><description><c>""</c> / <c>"1"</c>：正常离校（须提交论文）；</description></item>
///   <item><description><c>"2"</c>：非正常离校（如非毕业原因的研究生结业等，无需提交论文）。</description></item>
/// </list>
/// </para>
/// </summary>
public sealed class GraduationMode : ValueObject
{
    public const string Normal = "1";
    public const string WithoutThesis = "2";

    /// <summary>规范化后的模式值；空字符串按 <see cref="Normal"/> 处理。</summary>
    public string Value { get; }

    private GraduationMode(string value) => Value = value;

    /// <summary>解析离校模式，仅允许空（默认 1）、1、2，其余抛 <see cref="DomainException"/>。</summary>
    public static GraduationMode Parse(string? raw)
    {
        var normalized = (raw ?? string.Empty).Trim();
        if (normalized.Length == 0)
        {
            normalized = Normal;
        }

        if (normalized is not (Normal or WithoutThesis))
        {
            throw new DomainException($"离校模式仅支持 1（正常离校）或 2（非正常离校），实际为：{raw}");
        }

        return new GraduationMode(normalized);
    }

    /// <summary>由语义化枚举构造离校模式。</summary>
    public static GraduationMode FromType(GraduationModeType type) => type switch
    {
        GraduationModeType.Normal => new(Normal),
        GraduationModeType.WithoutThesis => new(WithoutThesis),
        _ => throw new DomainException($"不支持的离校模式：{type}")
    };

    /// <summary>是否需要校验论文提交情况（仅正常离校需要；非正常离校无需论文，本专科生仍免检）。</summary>
    public bool RequiresThesisCheck => Value == Normal;

    /// <summary>通过审核后写入读者备注的标记文本。</summary>
    public string DeactivateRemarkPrefix => Value == WithoutThesis
        ? "已办自助离校(无须交论文) "
        : "已办自助离校 ";

    /// <summary>通过审核后写入「论文提交状态」扩展字段的自动注销后缀。</summary>
    public string AutoLogoffSuffix => Value == WithoutThesis
        ? "自动注销(非正常离校)"
        : "自动注销(正常)";

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
