using System.Text.Json.Serialization;

namespace Graduate.Leave.Adapter.Models;

/// <summary>下游 /Graduation 的响应模型（仅取映射所需字段）。</summary>
public sealed record GraduationDownstreamResponse(
    [property: JsonPropertyName("code")] int Code,
    [property: JsonPropertyName("msg")] string? Msg,
    [property: JsonPropertyName("data")] GraduationDownstreamData? Data);

/// <summary>下游 /Graduation 的 data 负载。</summary>
public sealed record GraduationDownstreamData(
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("readerId")] string? ReaderId,
    [property: JsonPropertyName("readerType")] string? ReaderType,
    [property: JsonPropertyName("approved")] bool Approved);
