using System.Text.Json;
using System.Text.Json.Serialization;
using LibAuth.Cdut.Edu.Cn.Application.Common;

namespace LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Http;

/// <summary>
/// 解析 LSP 开放平台统一响应 JSON。
/// <para>
/// LSP 响应外层字段为 <c>{ success, errCode/errorCode, message, data }</c>；
/// 不同接口的错误码字段名可能不同，这里同时兼容 <c>errCode</c> 与 <c>errorCode</c>。
/// </para>
/// </summary>
public sealed class LibspApiResponseParser
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// 解析响应体为 <see cref="LibspApiResponse{T}"/>。
    /// </summary>
    /// <exception cref="LibspApiException">响应为空、JSON 无法解析或结构为空时抛出。</exception>
    public LibspApiResponse<T> Parse<T>(string body, int statusCode)
    {
        // 非 2xx 通常是网关/Spring 框架的 HTTP 错误（如 405 Method Not Allowed、500），
        // 其响应体并非 LSP 业务信封，message 常为无意义的 "No message available"；
        // 直接按 HTTP 失败返回带状态码的中文说明，避免把上游原文透传给调用方。
        if (statusCode is < 200 or >= 300)
        {
            return new LibspApiResponse<T>(false, statusCode, $"LSP 接口请求失败（HTTP {statusCode}）。", default);
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            throw new LibspApiException($"LSP 接口返回空响应（HTTP {statusCode}）。", statusCode);
        }

        LibspApiEnvelope<T>? envelope;
        try
        {
            envelope = JsonSerializer.Deserialize<LibspApiEnvelope<T>>(body, JsonOptions);
        }
        catch (JsonException ex)
        {
            var snippet = body.Length > 200 ? body[..200] : body;
            throw new LibspApiException($"LSP 接口返回内容无法解析（HTTP {statusCode}，响应：{snippet}）。", statusCode, ex);
        }

        if (envelope is null)
        {
            throw new LibspApiException("LSP 接口返回内容为空。", statusCode);
        }

        return new LibspApiResponse<T>(
            envelope.Success,
            envelope.GetErrorCode(),
            envelope.Message,
            envelope.Data);
    }

    /// <summary>LSP 响应外层信封模型。</summary>
    private sealed class LibspApiEnvelope<T>
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("errCode")]
        public int? ErrCode { get; set; }

        [JsonPropertyName("errorCode")]
        public int? ErrorCode { get; set; }

        [JsonPropertyName("message")]
        public string? Message { get; set; }

        [JsonPropertyName("data")]
        public T? Data { get; set; }

        /// <summary>
        /// 优先取 errCode，其次 errorCode；都没有时根据 success 生成 0 或 -1。
        /// </summary>
        public int GetErrorCode() => ErrCode ?? ErrorCode ?? (Success ? 0 : -1);
    }
}
