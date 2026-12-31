using LibAuth.Cdut.Edu.Cn.Application.Readers;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Thesis.Http;

namespace LibAuth.Cdut.Edu.Cn.Infrastructure.Thesis;

/// <summary>论文提交情况查询网关，直接委托 <see cref="ThesisApiClient"/> 实时查询。</summary>
public sealed class ThesisInfoGateway(ThesisApiClient client) : IThesisInfoGateway
{
    public Task<ThesisInfoDto?> QueryAsync(string pstuNumber, CancellationToken cancellationToken = default)
        => client.QueryAsync(pstuNumber, cancellationToken);
}
