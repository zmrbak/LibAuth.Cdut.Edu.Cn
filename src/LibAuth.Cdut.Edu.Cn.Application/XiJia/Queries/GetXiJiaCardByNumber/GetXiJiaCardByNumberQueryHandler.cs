using LibAuth.Cdut.Edu.Cn.Domain.XiJia;
using MediatR;

namespace LibAuth.Cdut.Edu.Cn.Application.XiJia.Queries.GetXiJiaCardByNumber;

/// <summary>处理按学工号查询一卡通信息请求。</summary>
public sealed class GetXiJiaCardByNumberQueryHandler(XiJiaCardQueryExecutor executor)
    : IRequestHandler<GetXiJiaCardByNumberQuery, string>
{
    public async Task<string> Handle(GetXiJiaCardByNumberQuery request, CancellationToken cancellationToken)
    {
        var payload = await executor.QueryAsync(CardQuery.ByCardNumber(request.CardNumber));
        return XiJiaCardQueryExecutor.FormatIndented(payload);
    }
}
