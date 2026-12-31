using LibAuth.Cdut.Edu.Cn.Domain.Graduation;

namespace LibAuth.Cdut.Edu.Cn.Infrastructure.Graduation;

/// <summary>
/// 离校审核数据访问端口的空实现：不访问数据库，所有方法为占位。
/// <para>
/// 后续接入真实 Oracle <c>gdlisnet.读者库</c> 时，替换此实现即可，
/// 无需改动 Domain / Application / Api 层。
/// </para>
/// </summary>
public sealed class PlaceholderGraduationReaderRepository : IGraduationReaderRepository
{
    public Task<GraduationReader?> FindByStudentNumberAsync(
        string studentNumber,
        CancellationToken cancellationToken = default) => Task.FromResult<GraduationReader?>(null);

    public Task DeactivateAsync(
        GraduationReader reader,
        GraduationMode mode,
        CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task WriteAuditLogAsync(
        GraduationReader reader,
        string name,
        GraduationMode mode,
        bool isApproved,
        CancellationToken cancellationToken = default) => Task.CompletedTask;
}
