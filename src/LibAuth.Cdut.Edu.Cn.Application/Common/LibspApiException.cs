namespace LibAuth.Cdut.Edu.Cn.Application.Common;

/// <summary>
/// 调用 LSP 开放平台失败时抛出的异常。
/// <para>
/// 既用于基础设施层包装网络/配置/解析错误，也用于透传上游 HTTP 错误码。
/// Api 层根据 <see cref="ErrorCode"/> 决定返回 HTTP 500（配置错误）或 502（上游错误）。
/// </para>
/// </summary>
public sealed class LibspApiException(string message, int? errorCode = null, Exception? innerException = null)
    : Exception(message, innerException)
{
    /// <summary>错误码，通常为 HTTP 状态码或上游业务错误码。</summary>
    public int? ErrorCode { get; } = errorCode;
}
