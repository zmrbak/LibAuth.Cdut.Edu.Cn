namespace LibAuth.Cdut.Edu.Cn.Domain.Graduation;

/// <summary>
/// 离校审核所依赖的读者库记录（对应 <c>gdlisnet.读者库</c> 的查询投影）。
/// <para>数据库访问留空期间，该类型作为仓储端口的返回契约，便于后续接入真实数据源。</para>
/// </summary>
public sealed record GraduationReader(
    string StuNumber,
    string StuName,
    string StuClass,
    int BookMoney,
    int BookCount,
    string Remark,
    string? LostOrCancelled,
    string? LibCode = null)
{
    /// <summary>LSP <c>patronStatus="0"</c> 表示注销；兼容旧读者库中文标记“注销”。</summary>
    private const string CancelledStatusLsp = "0";
    private const string CancelledStatusLegacy = "注销";

    /// <summary>需要论文提交检查的读者类型名称（来自 LSP <c>userGroupName</c>）。</summary>
    public const string ThesisRequiredClass = "博硕士研究生";

    /// <summary>读者是否已注销（已注销无需再查询欠费/未还书，也不需办理离校审核）。</summary>
    public bool IsCancelled => LostOrCancelled?.Trim() is CancelledStatusLsp or CancelledStatusLegacy;

    /// <summary>是否需要进行论文检查：仅「博硕士研究生」需要，其它读者类型一概不检查。</summary>
    public bool RequiresThesisCheck
        => string.Equals(StuClass?.Trim(), ThesisRequiredClass, StringComparison.Ordinal);
}
