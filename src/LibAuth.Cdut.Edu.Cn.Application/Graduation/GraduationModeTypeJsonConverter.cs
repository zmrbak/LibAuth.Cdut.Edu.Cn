using System.Text.Json;
using System.Text.Json.Serialization;
using LibAuth.Cdut.Edu.Cn.Domain.Graduation;

namespace LibAuth.Cdut.Edu.Cn.Application.Graduation;

/// <summary>
/// <see cref="GraduationModeType"/> 的 JSON 转换器。
/// <para>
/// 读取兼容：数字/字符串 <c>1</c>（正常离校）、<c>2</c>（非正常离校）及语义字符串
/// <c>normal</c>、<c>withoutThesis</c>（忽略大小写）；<c>null</c>/空字符串表示默认正常离校。
/// 写入统一输出语义字符串 <c>normal</c> / <c>withoutThesis</c>。
/// </para>
/// </summary>
public sealed class GraduationModeTypeJsonConverter : JsonConverter<GraduationModeType>
{
    public override bool HandleNull => true;

    public override GraduationModeType Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.Null => GraduationModeType.Normal,
            JsonTokenType.Number => reader.TryGetInt32(out var value) ? FromNumber(value) : throw new JsonException(),
            JsonTokenType.String => FromString(reader.GetString()),
            _ => throw new JsonException($"无法将 JSON 类型 {reader.TokenType} 转换为离校模式。")
        };
    }

    public override void Write(
        Utf8JsonWriter writer,
        GraduationModeType value,
        JsonSerializerOptions options)
    {
        var text = value switch
        {
            GraduationModeType.WithoutThesis => "withoutThesis",
            _ => "normal"
        };
        writer.WriteStringValue(text);
    }

    private static GraduationModeType FromNumber(int value) => value switch
    {
        1 => GraduationModeType.Normal,
        2 => GraduationModeType.WithoutThesis,
        _ => throw new JsonException($"不支持的离校模式编号：{value}")
    };

    private static GraduationModeType FromString(string? text)
    {
        var normalized = text?.Trim();
        if (string.IsNullOrEmpty(normalized))
        {
            return GraduationModeType.Normal;
        }

        return normalized.ToLowerInvariant() switch
        {
            "1" or "normal" => GraduationModeType.Normal,
            "2" or "withoutthesis" => GraduationModeType.WithoutThesis,
            _ => throw new JsonException($"不支持的离校模式：{text}")
        };
    }
}
