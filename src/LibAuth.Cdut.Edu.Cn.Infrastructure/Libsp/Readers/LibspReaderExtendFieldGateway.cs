using System.Text.Json.Serialization;
using LibAuth.Cdut.Edu.Cn.Application.Readers;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Endpoints;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Http;

namespace LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Readers;

/// <summary>
/// LSP 读者扩展字段网关实现（<see cref="IReaderExtendFieldGateway"/>）。
/// <para>
/// 查询调用 <c>GET /open/extendField/getExtendInfoByPrimaryId?primaryId=...</c>（文档 6.4）；
/// 修改调用 <c>POST /open/extendField/updateExtendInfoByPrimaryId</c>（文档 6.5）。
/// </para>
/// </summary>
public sealed class LibspReaderExtendFieldGateway(LibspApiClient apiClient) : IReaderExtendFieldGateway
{
    public async Task<ReaderExtendFieldQueryResult> QueryAsync(
        string primaryId,
        CancellationToken cancellationToken = default,
        bool useCache = true)
    {
        var relativePath = $"{LibspApiEndpoints.ExtendFieldQuery}?primaryId={Uri.EscapeDataString(primaryId)}";
        var cached = await apiClient.GetWithMetaAsync<ReaderExtendFieldData>(relativePath, cancellationToken, useCache);
        var response = cached.Response;

        return new ReaderExtendFieldQueryResult(
            response.Success, response.ErrorCode, response.Message, response.Data, cached.FetchedAt);
    }

    public async Task<ReaderExtendFieldUpdateResult> UpdateAsync(
        int userId,
        IReadOnlyList<ExtendFieldUpdateItem> items,
        CancellationToken cancellationToken = default)
    {
        var payload = new UpdatePayload(userId, items);
        var response = await apiClient.PostAsync<object?>(LibspApiEndpoints.ExtendFieldUpdate, payload, cancellationToken);

        return new ReaderExtendFieldUpdateResult(response.Success, response.ErrorCode, response.Message);
    }

    /// <summary>LSP 修改请求体（字段名与文档 6.5 入参一致）。</summary>
    private sealed record UpdatePayload(
        [property: JsonPropertyName("userId")] int UserId,
        [property: JsonPropertyName("list")] IReadOnlyList<ExtendFieldUpdateItem> List);
}
