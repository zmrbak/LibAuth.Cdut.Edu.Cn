using System.Text.Json.Serialization;
using LibAuth.Cdut.Edu.Cn.Application.Readers;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Authentication;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Endpoints;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Http;

namespace LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Readers;

/// <summary>
/// LSP 离校注销读者证网关实现（<see cref="IReaderLogoffGateway"/>）。
/// <para>调用 <c>POST /open/logoff2/</c>，将基础设施层响应转换为应用层结果模型；
/// <c>libCode</c> 来自 <c>/open/fu/userinfo/basicinfo/</c> 响应，<c>groupCode</c> 来自 <c>/oauth/token</c> 响应。</para>
/// </summary>
public sealed class LibspReaderLogoffGateway(
    LibspApiClient apiClient,
    LibspTokenProvider tokenProvider) : IReaderLogoffGateway
{
    // 上游未返回这两个必填参数时按文档示例兜底。
    private const string FallbackCode = "0000000000";

    public async Task<ReaderLogoffResult> LogoffAsync(
        string redrflag,
        string primaryId,
        string? libCode = null,
        CancellationToken cancellationToken = default)
    {
        var groupCode = await tokenProvider.GetGroupCodeAsync(cancellationToken);
        var payload = new LogoffPayload(
            redrflag,
            primaryId,
            string.IsNullOrWhiteSpace(libCode) ? FallbackCode : libCode.Trim(),
            string.IsNullOrWhiteSpace(groupCode) ? FallbackCode : groupCode);
        var response = await apiClient.PostAsync<ReaderLogoffData>(
            LibspApiEndpoints.ReaderLogoff,
            payload,
            cancellationToken);

        return new ReaderLogoffResult(response.Success, response.ErrorCode, response.Message, response.Data);
    }

    /// <summary>LSP 请求体（字段名与文档 6.3 入参一致）。</summary>
    private sealed record LogoffPayload(
        [property: JsonPropertyName("redrflag")] string Redrflag,
        [property: JsonPropertyName("primaryId")] string PrimaryId,
        [property: JsonPropertyName("libCode")] string LibCode,
        [property: JsonPropertyName("groupCode")] string GroupCode);
}
