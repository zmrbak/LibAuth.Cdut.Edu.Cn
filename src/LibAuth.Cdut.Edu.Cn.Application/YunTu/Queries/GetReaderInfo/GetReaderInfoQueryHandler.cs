using LibAuth.Cdut.Edu.Cn.Application.Common;
using MediatR;
using LibAuth.Cdut.Edu.Cn.Domain.YunTu;

namespace LibAuth.Cdut.Edu.Cn.Application.YunTu.Queries.GetReaderInfo;

/// <summary>
/// 处理按读者编号查询读者信息请求。
/// <para>
/// 将原始参数转换为 <see cref="ReaderId"/> 值对象后调用云图网关；
/// 该查询参数会作为 LSP 查询类型 2（账号）的 fieldValue。
/// </para>
/// </summary>
public sealed class GetReaderInfoQueryHandler(IYunTuGateway gateway)
    : IRequestHandler<GetReaderInfoQuery, ApiResponse<YunTuReaderDto>>
{
    public async Task<ApiResponse<YunTuReaderDto>> Handle(
        GetReaderInfoQuery request,
        CancellationToken cancellationToken)
    {
        var readerId = ReaderId.Create(request.ReaderId);
        return await gateway.GetReaderInfoAsync(readerId, request.UseCache, cancellationToken);
    }
}
