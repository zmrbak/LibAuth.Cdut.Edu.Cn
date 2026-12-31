using MediatR;
using LibAuth.Cdut.Edu.Cn.Application.Common;
using LibAuth.Cdut.Edu.Cn.Domain.Readers;

namespace LibAuth.Cdut.Edu.Cn.Application.Readers.Queries.QueryReaderBasicInfo;

/// <summary>
/// 处理原生 LSP 读者基础信息查询请求。
/// </summary>
public sealed class QueryReaderBasicInfoQueryHandler(IReaderInfoGateway gateway)
    : IRequestHandler<QueryReaderBasicInfoQuery, LibspResponse<ReaderInfoDto>>
{

    public async Task<LibspResponse<ReaderInfoDto>> Handle(
        QueryReaderBasicInfoQuery request,
        CancellationToken cancellationToken)
    {
        // 由领域值对象统一校验查询类型与查询值，再调用 LSP 网关。
        var query = ReaderQuery.Create(request.Type, request.FieldValue, request.LibCode, request.ContainAttr);
        var result = await gateway.GetBasicInfoAsync(query, cancellationToken);

        // 将网关结果映射为 LSP 风格的应用层响应。
        return new LibspResponse<ReaderInfoDto>(result.Success, result.ErrorCode, result.Message, result.Data);
    }
}
