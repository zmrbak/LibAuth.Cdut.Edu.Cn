using System.Text;

namespace Graduate.Leave.Adapter.Services;

/// <summary>
/// 把学校老系统传来的 <c>\xNN</c> 字节转义序列（如 <c>\xE6\x9D\xA8\xE9\xB9\x8F</c>）
/// 按 UTF-8 还原为原始文本（如「杨鹏」）；不含转义序列时原样返回。
/// </summary>
public static class HexEscapeDecoder
{
    public static string Decode(string? value)
    {
        if (string.IsNullOrEmpty(value) || !value.Contains("\\x", StringComparison.Ordinal))
        {
            return value ?? string.Empty;
        }

        var result = new StringBuilder(value.Length);
        var bytes = new List<byte>();

        for (var i = 0; i < value.Length;)
        {
            if (TryReadByte(value, i, out var b, out var next))
            {
                bytes.Add(b);
                i = next;
                continue;
            }

            FlushBytes(bytes, result);
            result.Append(value[i]);
            i++;
        }

        FlushBytes(bytes, result);
        return result.ToString();
    }

    private static bool TryReadByte(string value, int index, out byte b, out int next)
    {
        b = 0;
        next = index;
        if (index + 3 >= value.Length ||
            value[index] != '\\' || value[index + 1] != 'x' ||
            !TryHexDigit(value[index + 2], out var high) ||
            !TryHexDigit(value[index + 3], out var low))
        {
            return false;
        }

        b = (byte)((high << 4) | low);
        next = index + 4;
        return true;
    }

    private static bool TryHexDigit(char c, out int digit)
    {
        digit = c switch
        {
            >= '0' and <= '9' => c - '0',
            >= 'a' and <= 'f' => c - 'a' + 10,
            >= 'A' and <= 'F' => c - 'A' + 10,
            _ => -1
        };
        return digit >= 0;
    }

    private static void FlushBytes(List<byte> bytes, StringBuilder result)
    {
        if (bytes.Count == 0) return;
        result.Append(Encoding.UTF8.GetString(bytes.ToArray()));
        bytes.Clear();
    }
}
