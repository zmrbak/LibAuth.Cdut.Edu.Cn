using Graduate.Leave.Adapter.Services;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Application;

/// <summary>HexEscapeDecoder 将 xNN 字节转义按 UTF-8 还原为文本的测试。</summary>
public class HexEscapeDecoderTests
{
    [Fact]
    public void Decode_WhenXEscapedChinese_ShouldRestoreUtf8Text()
        => Assert.Equal("杨鹏", HexEscapeDecoder.Decode(@"\xe6\x9d\xa8\xe9\xb9\x8f"));

    [Fact]
    public void Decode_WhenUppercaseHexDigits_ShouldRestoreUtf8Text()
        => Assert.Equal("杨鹏", HexEscapeDecoder.Decode(@"\xE6\x9D\xA8\xE9\xB9\x8F"));

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("2022050219", "2022050219")]
    [InlineData("张三", "张三")]
    public void Decode_WhenNoEscapeSequence_ShouldReturnOriginal(string? input, string expected)
        => Assert.Equal(expected, HexEscapeDecoder.Decode(input));

    [Fact]
    public void Decode_WhenMixedTextAndEscapes_ShouldDecodeOnlyByteRuns()
        => Assert.Equal("A杨鹏B", HexEscapeDecoder.Decode(@"A\xE6\x9D\xA8\xE9\xB9\x8FB"));

    [Fact]
    public void Decode_WhenIncompleteOrInvalidEscape_ShouldKeepLiteral()
        => Assert.Equal(@"\xZZ\xE", HexEscapeDecoder.Decode(@"\xZZ\xE"));
}
