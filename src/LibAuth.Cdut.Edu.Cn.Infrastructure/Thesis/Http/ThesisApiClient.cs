using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using LibAuth.Cdut.Edu.Cn.Application.Readers;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Thesis.Configuration;

namespace LibAuth.Cdut.Edu.Cn.Infrastructure.Thesis.Http;

/// <summary>
/// 论文系统 <c>/api/studentInfo.htm?pstuNumber=...</c> HTTP 客户端，实时请求、不缓存。
/// <para>网络异常、非成功状态码或 <c>success=false</c> 均返回 <c>null</c> 并记日志，由调用方降级处理。</para>
/// </summary>
public sealed class ThesisApiClient(
    HttpClient httpClient,
    IOptions<ThesisOptions> options,
    ILogger<ThesisApiClient> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ThesisOptions _options = options.Value;

    public async Task<ThesisInfoDto?> QueryAsync(string pstuNumber, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(pstuNumber))
        {
            return null;
        }

        var requestUri = $"{_options.BaseUrl.TrimEnd('/')}/api/studentInfo.htm?pstuNumber={Uri.EscapeDataString(pstuNumber.Trim())}";
        try
        {
            using var response = await httpClient.GetAsync(requestUri, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("论文系统查询失败：pstuNumber={PstuNumber}, status={StatusCode}",
                    pstuNumber, (int)response.StatusCode);
                return null;
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            var info = JsonSerializer.Deserialize<ThesisInfoDto>(body, JsonOptions);
            if (info is not { Success: true })
            {
                logger.LogWarning("论文系统返回未成功：pstuNumber={PstuNumber}, body={Body}", pstuNumber, body);
                return null;
            }

            // 论文系统会把特殊字符（如 /）做 HTML 实体编码回显（&#x2F;），解码后再做身份比对。
            info.PstuNumber = WebUtility.HtmlDecode(info.PstuNumber);
            info.PstuZhName = WebUtility.HtmlDecode(info.PstuZhName);
            return info;
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "论文系统请求失败：pstuNumber={PstuNumber}", pstuNumber);
            return null;
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "论文系统请求超时：pstuNumber={PstuNumber}", pstuNumber);
            return null;
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "论文系统响应解析失败：pstuNumber={PstuNumber}", pstuNumber);
            return null;
        }
    }
}
