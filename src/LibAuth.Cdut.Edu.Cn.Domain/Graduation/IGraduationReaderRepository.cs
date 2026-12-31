namespace LibAuth.Cdut.Edu.Cn.Domain.Graduation;

/// <summary>
/// 离校审核数据访问端口（对应 Oracle <c>gdlisnet.读者库</c> 与 <c>ZDY_离校审核日志</c>）。
/// <para>
/// 当前基础设施层提供空实现，不访问数据库；后续接入真实数据源时替换实现即可，不影响领域与应用层。
/// </para>
/// </summary>
public interface IGraduationReaderRepository
{
    /// <summary>按借书证号查询读者库记录。</summary>
    Task<GraduationReader?> FindByStudentNumberAsync(string studentNumber, CancellationToken cancellationToken = default);

    /// <summary>通过离校审核后，将读者状态置为“停用”并更新备注。</summary>
    Task DeactivateAsync(GraduationReader reader, GraduationMode mode, CancellationToken cancellationToken = default);

    /// <summary>写入/更新离校审核日志。</summary>
    Task WriteAuditLogAsync(
        GraduationReader reader,
        string name,
        GraduationMode mode,
        bool isApproved,
        CancellationToken cancellationToken = default);
}
