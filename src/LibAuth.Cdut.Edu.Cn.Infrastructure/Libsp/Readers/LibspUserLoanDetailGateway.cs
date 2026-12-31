using System.Text.Json.Serialization;
using LibAuth.Cdut.Edu.Cn.Application.Readers;
using LibAuth.Cdut.Edu.Cn.Domain.Readers;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Endpoints;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Http;

namespace LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Readers;

/// <summary>
/// LSP 欠费与未还书信息查询网关实现（<see cref="IUserLoanDetailGateway"/>）。
/// <para>调用 <c>POST /open/userLoanDetail</c>，将基础设施层响应转换为应用层结果模型。</para>
/// </summary>
public sealed class LibspUserLoanDetailGateway(LibspApiClient apiClient) : IUserLoanDetailGateway
{
    public async Task<UserLoanDetailQueryResult> GetAsync(
        CredentialType userIdType,
        string primaryId,
        CancellationToken cancellationToken = default)
    {
        var payload = new UserLoanDetailPayload(userIdType.ToLspCode(), primaryId);
        var response = await apiClient.PostAsync<UserLoanDetailDto>(
            LibspApiEndpoints.UserLoanDetail,
            payload,
            cancellationToken);

        return new UserLoanDetailQueryResult(response.Success, response.ErrorCode, response.Message, response.Data);
    }

    /// <summary>LSP 请求体（字段名与文档 4.1 入参一致）。</summary>
    private sealed record UserLoanDetailPayload(
        [property: JsonPropertyName("userIdType")] string UserIdType,
        [property: JsonPropertyName("primaryId")] string PrimaryId);
}
