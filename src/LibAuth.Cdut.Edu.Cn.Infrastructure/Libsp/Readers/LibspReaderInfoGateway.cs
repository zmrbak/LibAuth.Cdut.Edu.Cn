using System.Text.Json.Serialization;
using LibAuth.Cdut.Edu.Cn.Application.Readers;
using LibAuth.Cdut.Edu.Cn.Domain.Readers;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Endpoints;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Http;

namespace LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Readers;

/// <summary>
/// LSP 读者基础信息查询网关实现（<see cref="IReaderInfoGateway"/>）。
/// <para>
/// 将领域查询条件 <see cref="ReaderQuery"/> 转换为 LSP 请求体并调用
/// <see cref="LibspApiClient"/>，再把 LSP 响应转换为应用层
/// <see cref="ReaderInfoQueryResult"/>。
/// </para>
/// </summary>
public sealed class LibspReaderInfoGateway(LibspApiClient apiClient) : IReaderInfoGateway
{

    /// <summary>
    /// 调用 LSP <c>/open/fu/userinfo/basicinfo/</c> 接口查询读者信息。
    /// </summary>
    public async Task<ReaderInfoQueryResult> GetBasicInfoAsync(
        ReaderQuery query,
        CancellationToken cancellationToken = default,
        bool useCache = true)
    {
        var payload = new BasicInfoPayload(query.Type, query.FieldValue, query.LibCode, query.ContainAttr);
        var cached = await apiClient.PostWithMetaAsync<ReaderInfoDto>(
            LibspApiEndpoints.ReaderBasicInfo,
            payload,
            cancellationToken,
            useCache);
        var response = cached.Response;

        // 将基础设施层响应模型转换成应用层结果模型，避免上层依赖 Infrastructure 类型。
        return new ReaderInfoQueryResult(
            response.Success, response.ErrorCode, response.Message, response.Data, cached.FetchedAt);
    }

    /// <summary>
    /// LSP 请求体（字段名与 LSP 接口一致）。
    /// </summary>
    private sealed record BasicInfoPayload(
        [property: JsonPropertyName("type")] string Type,
        [property: JsonPropertyName("fieldValue")] string FieldValue,
        [property: JsonPropertyName("libCode")] string? LibCode,
        [property: JsonPropertyName("containAttr")] bool ContainAttr);
}
