using LibAuth.Cdut.Edu.Cn.Application.Common;
using LibAuth.Cdut.Edu.Cn.Application.Readers;
using LibAuth.Cdut.Edu.Cn.Application.YunTu;
using LibAuth.Cdut.Edu.Cn.Domain.Readers;
using LibAuth.Cdut.Edu.Cn.Domain.YunTu;
using LibAuth.Cdut.Edu.Cn.Infrastructure.YunTu.Mapping;

namespace LibAuth.Cdut.Edu.Cn.Infrastructure.YunTu.Gateways;

/// <summary>
/// 云图网关实现：把云图查询转换成 LSP 查询，再把 LSP 数据映射为云图响应。
/// <para>缓存统一由 <c>LibspApiClient</c> 出口提供，本类仅透传 <c>useCache</c> 策略。</para>
/// </summary>
public sealed class YunTuReaderInfoGateway(IReaderInfoGateway readerInfoGateway) : IYunTuGateway
{
    /// <summary>按卡号查询：对应 LSP 查询类型 1（证号/条码号），并携带请求卡号作为映射回退值。</summary>
    public Task<ApiResponse<YunTuReaderDto>> GetCardInfoAsync(
        CardMac cardMac,
        bool useCache = true,
        CancellationToken cancellationToken = default)
    {
        var query = YunTuReaderQueryFactory.CreateCardInfoQuery(cardMac.Value);
        return QueryAsync(query, fallbackCardMac: cardMac.Value, useCache, cancellationToken);
    }

    /// <summary>按读者编号查询：对应 LSP 查询类型 2（账号）。</summary>
    public Task<ApiResponse<YunTuReaderDto>> GetReaderInfoAsync(
        ReaderId readerId,
        bool useCache = true,
        CancellationToken cancellationToken = default)
    {
        var query = YunTuReaderQueryFactory.CreateReaderInfoQuery(readerId.Value);
        return QueryAsync(query, fallbackCardMac: null, useCache, cancellationToken);
    }

    /// <summary>
    /// 执行 LSP 查询，并按“上游失败 / 未查到 / 成功”三种情况生成云图响应。
    /// </summary>
    private async Task<ApiResponse<YunTuReaderDto>> QueryAsync(
        ReaderQuery query,
        string? fallbackCardMac,
        bool useCache,
        CancellationToken cancellationToken)
    {
        var result = await readerInfoGateway.GetBasicInfoAsync(query, cancellationToken, useCache);
        if (!result.Success)
        {
            // 上游明确返回业务失败：透传错误码与消息，data 为 null。
            return YunTuResponseFactory.FromFailure(result);
        }

        if (result.Data is null)
        {
            // 上游成功但无数据：按云图约定返回 code=1 + 未查询到读者信息。
            return YunTuResponseFactory.NotFound();
        }

        var dto = YunTuReaderMapper.Map(result.Data, fallbackCardMac);
        return YunTuResponseFactory.Success(dto);
    }
}
