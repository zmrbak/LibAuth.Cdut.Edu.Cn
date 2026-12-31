using System.Net.Http.Json;
using Graduate.Leave.Adapter.Configuration;
using Graduate.Leave.Adapter.Models;
using Microsoft.Extensions.Options;

namespace Graduate.Leave.Adapter.Services;

/// <summary>下游 /Graduation 的 HTTP 实现。</summary>
public sealed class GraduationDownstream(
    HttpClient httpClient,
    IOptions<LeaveAdapterOptions> options,
    ILogger<GraduationDownstream> logger) : IGraduationDownstream
{
    private readonly LeaveAdapterOptions _options = options.Value;

    public async Task<GraduationDownstreamResponse?> PostGraduationAsync(
        string readerId,
        string name,
        string mode,
        bool useCache = true,
        CancellationToken cancellationToken = default)
    {
        var url = _options.GraduationBaseUrl.TrimEnd('/') + "/Graduation";
        var payload = new
        {
            readerId,
            name,
            mode,
            useCache
        };

        try
        {
            using var response = await httpClient.PostAsJsonAsync(url, payload, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("下游 /Graduation 返回非成功状态：{StatusCode}", (int)response.StatusCode);
                return null;
            }

            return await response.Content.ReadFromJsonAsync<GraduationDownstreamResponse>(cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            logger.LogWarning(ex, "调用下游 /Graduation 失败：{Url}", url);
            return null;
        }
    }
}
