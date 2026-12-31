using LibAuth.Cdut.Edu.Cn.Application.Graduation;
using LibAuth.Cdut.Edu.Cn.Application.Readers;
using LibAuth.Cdut.Edu.Cn.Domain.Graduation;

namespace LibAuth.Cdut.Edu.Cn.Infrastructure.Thesis;

/// <summary>
/// 离校论文信息查询实现：把论文系统响应映射为 <see cref="ThesisSubmission"/>，
/// 由领域规则判定状态是否「已审核」及学工号/姓名是否匹配。
/// </summary>
public sealed class ThesisSubmissionGateway(IThesisInfoGateway thesisInfoGateway) : IThesisSubmissionGateway
{
    public async Task<ThesisSubmission?> GetSubmissionAsync(
        string studentNumber,
        CancellationToken cancellationToken = default)
    {
        var info = await thesisInfoGateway.QueryAsync(studentNumber, cancellationToken);
        return info is null
            ? null
            : new ThesisSubmission(info.PaperSubmitStatus, info.PstuNumber, info.PstuZhName);
    }
}
