using System.Text.Json.Serialization;

namespace LibAuth.Cdut.Edu.Cn.Application.Readers;

/// <summary>
/// LSP 详细读者信息组合模型：读者基础信息（含 <c>userAttrs</c>/<c>userAddresses</c>、
/// 论文提交状态与扩展字段列表），并分别携带两块数据实际从 LSP 拉取的时间（中国时间 UTC+8），便于用户判断数据新鲜度。
/// </summary>
public sealed record ReaderDetailDto(
    [property: JsonPropertyName("readerInfo")] ReaderInfoDto ReaderInfo,
    [property: JsonPropertyName("readerInfoFetchedAt")] DateTimeOffset? ReaderInfoFetchedAt = null,
    [property: JsonPropertyName("extendFieldsFetchedAt")] DateTimeOffset? ExtendFieldsFetchedAt = null);
