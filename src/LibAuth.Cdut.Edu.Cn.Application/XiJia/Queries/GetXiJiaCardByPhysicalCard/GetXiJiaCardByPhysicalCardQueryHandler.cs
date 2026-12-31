using LibAuth.Cdut.Edu.Cn.Domain.XiJia;
using MediatR;

namespace LibAuth.Cdut.Edu.Cn.Application.XiJia.Queries.GetXiJiaCardByPhysicalCard;

/// <summary>处理按物理卡号查询一卡通信息请求。</summary>
public sealed class GetXiJiaCardByPhysicalCardQueryHandler(XiJiaCardQueryExecutor executor)
    : IRequestHandler<GetXiJiaCardByPhysicalCardQuery, string>
{
    public Task<string> Handle(GetXiJiaCardByPhysicalCardQuery request, CancellationToken cancellationToken)
        => executor.QueryAsync(CardQuery.ByPhysicalCard(request.CardMac, request.IsHex));
}
