namespace LibAuth.Cdut.Edu.Cn.Domain.Graduation;

/// <summary>
/// 离校模式枚举（对应旧参数 n4 的取值，供请求契约使用）。
/// </summary>
public enum GraduationModeType
{
    /// <summary>正常离校（须提交论文），对应 "1"。</summary>
    Normal = 1,

    /// <summary>非正常离校（如非毕业原因的研究生结业等，无需提交论文），对应 "2"。</summary>
    WithoutThesis = 2
}
