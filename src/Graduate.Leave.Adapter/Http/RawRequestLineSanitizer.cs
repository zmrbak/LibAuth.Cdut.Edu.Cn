namespace Graduate.Leave.Adapter.Http;

/// <summary>
/// 清洗原始 HTTP 请求行：仅把 request-target 中的裸高字节（&gt;= 0x80）按 UTF-8 字节逐个 percent-encode，
/// 其余字节（含已编码的 <c>%XX</c>、ASCII、方法名与 HTTP 版本）原样保留。
/// <para>用于兼容把中文直接拼进 URL、未做 URL 编码的旧客户端；编码后 Kestrel 可正常解析，ASP.NET Core 再按 UTF-8 解码回中文。</para>
/// </summary>
public static class RawRequestLineSanitizer
{
    private const int MaxRequestLineLength = 64 * 1024;

    /// <summary>读取一行原始请求行字节（含行尾 CRLF 或 LF）。</summary>
    public static async Task<byte[]> ReadRequestLineAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var one = new byte[1];
        while (true)
        {
            var read = await stream.ReadAsync(one, cancellationToken);
            if (read == 0) break;
            buffer.WriteByte(one[0]);
            if (buffer.Length > MaxRequestLineLength)
            {
                throw new InvalidOperationException("HTTP 请求行过长");
            }

            if (one[0] == '\n') break;
        }

        return buffer.ToArray();
    }

    /// <summary>把请求行中 request-target 的裸高字节 percent-encode，返回新的字节数组。</summary>
    public static byte[] SanitizeRequestLine(ReadOnlySpan<byte> line)
    {
        var firstSpace = line.IndexOf((byte)' ');
        if (firstSpace < 0) return line.ToArray();

        var afterMethod = line[(firstSpace + 1)..];
        var secondSpace = afterMethod.IndexOf((byte)' ');
        if (secondSpace < 0) return line.ToArray();

        var target = afterMethod[..secondSpace];
        using var buffer = new MemoryStream(line.Length + target.Length * 2);
        buffer.Write(line[..(firstSpace + 1)]); // METHOD + SP
        foreach (var b in target)
        {
            if (b >= 0x80)
            {
                buffer.WriteByte((byte)'%');
                buffer.WriteByte(ToHex(b >> 4));
                buffer.WriteByte(ToHex(b & 0x0F));
            }
            else
            {
                buffer.WriteByte(b);
            }
        }

        buffer.Write(afterMethod[secondSpace..]); // SP + HTTP/1.x + CRLF
        return buffer.ToArray();
    }

    private static byte ToHex(int value) => (byte)(value < 10 ? '0' + value : 'A' + (value - 10));
}
