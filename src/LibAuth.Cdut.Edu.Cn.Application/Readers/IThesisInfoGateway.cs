namespace LibAuth.Cdut.Edu.Cn.Application.Readers;

/// <summary>论文提交情况查询端口（对接论文系统 <c>/api/studentInfo.htm</c>，实时查询、不缓存）。</summary>
public interface IThesisInfoGateway
{
    /// <summary>
    /// 按学号查询论文提交情况。
    /// <returns>论文信息；查询失败、无响应或 <c>success=false</c> 时返回 <c>null</c>。</returns>
    /// </summary>
    Task<ThesisInfoDto?> QueryAsync(string pstuNumber, CancellationToken cancellationToken = default);
}
