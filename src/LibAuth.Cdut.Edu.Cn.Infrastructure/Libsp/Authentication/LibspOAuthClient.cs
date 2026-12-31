using System.Text;
using Microsoft.Extensions.Options;
using LibAuth.Cdut.Edu.Cn.Application.Common;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Configuration;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Endpoints;

namespace LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Authentication;

/// <summary>
/// LSP OAuth 客户端：按 client_credentials 模式请求 access_token。
/// </summary>
public sealed class LibspOAuthClient(
    HttpClient httpClient,
    IOptions<LibspOptions> options,
    LibspTokenResponseParser responseParser)
{
    private readonly LibspOptions _options = options.Value;

    /// <summary>
    /// 请求 LSP 认证接口获取新的 token 并解析响应。
    /// </summary>
    /// <exception cref="LibspApiException">
    /// 未配置 ClientId/ClientSecret、网络失败、超时或响应解析失败时抛出。
    /// </exception>
    public async Task<LibspToken> GetTokenAsync(CancellationToken cancellationToken = default)
    {
        // 配置校验失败使用 ErrorCode=500，Api 层会映射为 HTTP 500 而不是 502。
        if (string.IsNullOrWhiteSpace(_options.ClientId) || string.IsNullOrWhiteSpace(_options.ClientSecret))
        {
            throw new LibspApiException("未配置 OpenLibspCn:ClientId 或 OpenLibspCn:ClientSecret。", 500);
        }

        // LSP 认证接口为 GET，但仍要求携带 JSON Content-Type 与 X-Requested-With 头。
        using var request = new HttpRequestMessage(HttpMethod.Get, LibspApiEndpoints.BuildOAuthTokenUri(_options))
        {
            Content = new StringContent(string.Empty, Encoding.UTF8, "application/json"),
        };
        request.Content.Headers.ContentType!.CharSet = "UTF-8";
        request.Headers.TryAddWithoutValidation("X-Requested-With", "XMLHttpRequest");

        HttpResponseMessage response;
        try
        {
            response = await httpClient.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new LibspApiException("请求 LSP 认证接口失败。", null, ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            // HttpClient 超时也会抛 TaskCanceledException；仅当不是调用方主动取消时按超时处理。
            throw new LibspApiException("请求 LSP 认证接口超时。", null, ex);
        }

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            return responseParser.Parse(body, (int)response.StatusCode);
        }
    }
}
