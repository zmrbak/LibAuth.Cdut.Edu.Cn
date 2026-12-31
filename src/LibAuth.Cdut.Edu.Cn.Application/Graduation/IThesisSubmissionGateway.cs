using LibAuth.Cdut.Edu.Cn.Domain.Graduation;

namespace LibAuth.Cdut.Edu.Cn.Application.Graduation;

/// <summary>
/// 读者论文提交情况查询端口，供离校审核判定使用。
/// <para>由论文系统 <c>/api/studentInfo.htm</c> 实时查询；本专科生与非正常离校模式无需论文检查。</para>
/// </summary>
public interface IThesisSubmissionGateway
{
    /// <summary>查询论文系统返回的完整提交信息（状态、学工号、姓名）。</summary>
    /// <returns>论文提交信息；查询失败、无响应或 <c>success=false</c> 时返回 <c>null</c>。</returns>
    Task<ThesisSubmission?> GetSubmissionAsync(
        string studentNumber,
        CancellationToken cancellationToken = default);
}
