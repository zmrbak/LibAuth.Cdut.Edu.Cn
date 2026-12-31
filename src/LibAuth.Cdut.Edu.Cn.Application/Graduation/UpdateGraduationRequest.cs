using System.Text.Json.Serialization;
using LibAuth.Cdut.Edu.Cn.Domain.Graduation;

namespace LibAuth.Cdut.Edu.Cn.Application.Graduation;

/// <summary>
/// 毕业离校更新请求体（POST <c>/Graduation</c>，审核通过时执行读者证注销与扩展字段写入）。
/// <para>
/// <c>mode</c> 为语义化枚举 <see cref="GraduationModeType"/>，缺省默认 <see cref="GraduationModeType.Normal"/>（正常离校）；
/// JSON 可传 <c>"normal"</c>/<c>"withoutThesis"</c> 或兼容旧值 <c>"1"</c>/<c>"2"</c>（数字亦可）。
/// </para>
/// <code>{"readerId":"202510130308","name":"张三","mode":"normal","useCache":true}</code>
/// </summary>
public sealed record UpdateGraduationRequest(
    [property: JsonPropertyName("readerId")] string? ReaderId,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("mode")]
    [property: JsonConverter(typeof(GraduationModeTypeJsonConverter))]
    GraduationModeType Mode = GraduationModeType.Normal,
    [property: JsonPropertyName("useCache")] bool UseCache = true);
