using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Configuration;

namespace LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Endpoints;

/// <summary>
/// LSP 开放平台接口路径与 URL 构造工具。
/// 集中维护路径常量，避免在多个客户端中硬编码。
/// </summary>
public static class LibspApiEndpoints
{
    /// <summary>OAuth 获取 access_token 的路径。</summary>
    public const string OAuthToken = "/oauth/token";

    /// <summary>
    /// 读者基础信息查询路径。
    /// 注意：LSP 要求末尾带斜杠，缺少斜杠可能返回 405。
    /// </summary>
    public const string ReaderBasicInfo = "/open/fu/userinfo/basicinfo/";

    /// <summary>
    /// 查询读者欠费与未还书信息路径（文档 4.1）。
    /// 与 <see cref="ReaderBasicInfo"/> 相同，LSP 要求末尾带斜杠，否则可能返回 405。
    /// </summary>
    public const string UserLoanDetail = "/open/userLoanDetail/";

    /// <summary>离校注销读者证路径（文档 6.3），与其余 <c>/open</c> 接口一致补末尾斜杠。</summary>
    public const string ReaderLogoff = "/open/logoff2/";

    /// <summary>
    /// 读者扩展字段查询路径（文档 6.4），GET，后接 <c>?primaryId={读者账号}</c>。
    /// 与其余 <c>/open</c> 接口一致补末尾斜杠，避免 LSP 返回 405。
    /// </summary>
    public const string ExtendFieldQuery = "/open/extendField/getExtendInfoByPrimaryId/";

    /// <summary>读者扩展字段修改路径（文档 6.5），POST。</summary>
    public const string ExtendFieldUpdate = "/open/extendField/updateExtendInfoByPrimaryId";

    /// <summary>可缓存的只读端点路径（写操作如注销/扩展字段修改不在此列）。</summary>
    private static readonly HashSet<string> CacheableEndpoints = new(StringComparer.OrdinalIgnoreCase)
    {
        ReaderBasicInfo,
        UserLoanDetail,
        ExtendFieldQuery,
    };

    /// <summary>判断相对路径是否为可缓存的只读 LSP 端点（忽略查询串）。</summary>
    public static bool IsCacheable(string relativePath)
    {
        var path = relativePath.Split('?', 2)[0];
        return CacheableEndpoints.Contains(path);
    }

    /// <summary>
    /// 构造客户端凭据模式获取 token 的完整 GET 地址。
    /// 所有查询参数均做 URL 编码，Scope 为空时回退为 <c>x</c>。
    /// </summary>
    public static Uri BuildOAuthTokenUri(LibspOptions options)
    {
        var scope = string.IsNullOrWhiteSpace(options.Scope) ? "x" : options.Scope.Trim();
        var query =
            "grant_type=client_credentials" +
            $"&scope={Uri.EscapeDataString(scope)}" +
            $"&client_id={Uri.EscapeDataString(options.ClientId)}" +
            $"&client_secret={Uri.EscapeDataString(options.ClientSecret)}";

        return new Uri($"{GetBaseUrl(options)}{OAuthToken}?{query}");
    }

    /// <summary>
    /// 根据配置的基础地址与相对路径拼接完整接口地址。
    /// </summary>
    public static Uri BuildUri(LibspOptions options, string relativePath)
        => new($"{GetBaseUrl(options)}{relativePath}");

    private static string GetBaseUrl(LibspOptions options)
        => string.IsNullOrWhiteSpace(options.BaseUrl) ? LibspOptions.DefaultBaseUrl : options.BaseUrl.TrimEnd('/');
}
