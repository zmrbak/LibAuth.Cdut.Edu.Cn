using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using LibAuth.Cdut.Edu.Cn.Domain.XiJia;

namespace LibAuth.Cdut.Edu.Cn.Application.XiJia.Queries;

/// <summary>一卡通查询执行器：封装令牌获取、查询与失效重试，供各 QueryHandler 复用。</summary>
public sealed class XiJiaCardQueryExecutor(
    IXiJiaTokenProvider tokenProvider,
    IXiJiaGateway gateway,
    XiJiaSettings settings)
{
    public async Task<string> QueryAsync(CardQuery query)
    {
        string? result;
        do
        {
            var token = await tokenProvider.GetAccessTokenAsync(settings.AppKey, settings.AppSecret).ConfigureAwait(false);
            result = await gateway.QueryAsync(token, query).ConfigureAwait(false);
            if (string.IsNullOrEmpty(result)) tokenProvider.Invalidate();
        } while (string.IsNullOrEmpty(result));
        return result;
    }

    /// <summary>将外部 JSON 文本格式化为带缩进的 Unicode 友好文本（仅按学工号查询使用）。</summary>
    public static string FormatIndented(string json)
    {
        var document = JsonDocument.Parse(json);
        return JsonSerializer.Serialize(document, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
        });
    }
}
