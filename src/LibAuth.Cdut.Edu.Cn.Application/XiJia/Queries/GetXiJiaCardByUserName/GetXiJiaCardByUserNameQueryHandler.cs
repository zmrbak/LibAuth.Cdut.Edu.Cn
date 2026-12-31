using LibAuth.Cdut.Edu.Cn.Domain.XiJia;
using MediatR;

namespace LibAuth.Cdut.Edu.Cn.Application.XiJia.Queries.GetXiJiaCardByUserName;

/// <summary>处理按姓名查询一卡通信息请求。</summary>
public sealed class GetXiJiaCardByUserNameQueryHandler(XiJiaCardQueryExecutor executor)
    : IRequestHandler<GetXiJiaCardByUserNameQuery, string>
{
    public Task<string> Handle(GetXiJiaCardByUserNameQuery request, CancellationToken cancellationToken)
        => executor.QueryAsync(CardQuery.ByUserName(request.UserName));
}
