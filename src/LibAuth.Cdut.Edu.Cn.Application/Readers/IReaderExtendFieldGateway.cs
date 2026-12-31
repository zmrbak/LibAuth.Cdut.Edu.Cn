using System.Text.Json.Serialization;

namespace LibAuth.Cdut.Edu.Cn.Application.Readers;

/// <summary>
/// LSP 读者扩展字段网关端口（文档 6.4 查询 / 6.5 修改）。
/// <para>供离校审核流程按需读取或更新读者扩展字段（如论文提交标记），Application 层不依赖 LSP 的 HTTP 细节。</para>
/// </summary>
public interface IReaderExtendFieldGateway
{
    /// <summary>按读者账号查询扩展字段列表（<c>GET /open/extendField/getExtendInfoByPrimaryId</c>）。</summary>
    /// <param name="primaryId">读者账号。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <param name="useCache">是否优先读取 LSP 缓存；false 时跳过读取并刷新。</param>
    Task<ReaderExtendFieldQueryResult> QueryAsync(
        string primaryId,
        CancellationToken cancellationToken = default,
        bool useCache = true);

    /// <summary>按读者 ID 修改扩展字段内容（<c>POST /open/extendField/updateExtendInfoByPrimaryId</c>）。</summary>
    Task<ReaderExtendFieldUpdateResult> UpdateAsync(
        int userId,
        IReadOnlyList<ExtendFieldUpdateItem> items,
        CancellationToken cancellationToken = default);
}

/// <summary>扩展字段查询结果。</summary>
/// <param name="FetchedAt">数据实际从 LSP 拉取的 UTC 时刻（缓存命中时为原写入时刻）。</param>
public sealed record ReaderExtendFieldQueryResult(
    bool Success,
    int ErrorCode,
    string? Message,
    ReaderExtendFieldData? Data,
    DateTimeOffset? FetchedAt = null);

/// <summary>扩展字段查询返回的 data 负载（文档 6.4）。</summary>
public sealed class ReaderExtendFieldData
{
    [JsonPropertyName("data")]
    public List<ExtendFieldItem>? Items { get; set; }

    [JsonPropertyName("totalCount")]
    public int TotalCount { get; set; }

    /// <summary>读者 ID，修改扩展字段时需要用到。</summary>
    [JsonPropertyName("userId")]
    public int UserId { get; set; }
}

/// <summary>单条扩展字段（查询返回的一项）。</summary>
public sealed class ExtendFieldItem
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("content")]
    public string? Content { get; set; }
}

/// <summary>扩展字段修改结果（文档 6.5，data 为 null）。</summary>
public sealed record ReaderExtendFieldUpdateResult(
    bool Success,
    int ErrorCode,
    string? Message);

/// <summary>扩展字段修改项：由查询返回的 <c>id</c> 与新的 <c>content</c> 组成。</summary>
public sealed record ExtendFieldUpdateItem(
    [property: JsonPropertyName("extendFieldId")] int ExtendFieldId,
    [property: JsonPropertyName("extendFieldContent")] string ExtendFieldContent);
