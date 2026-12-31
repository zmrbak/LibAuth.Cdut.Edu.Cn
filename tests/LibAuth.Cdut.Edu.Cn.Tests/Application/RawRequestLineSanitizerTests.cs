using System.Text;
using Graduate.Leave.Adapter.Http;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Application;

/// <summary>前置容错代理的请求行清洗与监听地址解析测试。</summary>
public class RawRequestLineSanitizerTests
{
    [Fact]
    public void SanitizeRequestLine_WhenRawUtf8InQuery_ShouldPercentEncodeOnlyHighBytes()
    {
        // \xE8\x83\xA1\xE9\x9C\x87 = "胡震" 的 UTF-8 字节，按客户端裸字节方式拼接在 URL 中。
        var line = Bytes("GET /GetLibUsersLX.asmx/GetUserInFoLX?n2=");
        var rawName = new byte[] { 0xE8, 0x83, 0xA1, 0xE9, 0x9C, 0x87 };
        var suffix = Bytes("&n1=2022020916&n4=1 HTTP/1.1\r\n");
        var full = line.Concat(rawName).Concat(suffix).ToArray();

        var sanitized = RawRequestLineSanitizer.SanitizeRequestLine(full);
        var text = Encoding.ASCII.GetString(sanitized);

        Assert.Equal(
            "GET /GetLibUsersLX.asmx/GetUserInFoLX?n2=%E8%83%A1%E9%9C%87&n1=2022020916&n4=1 HTTP/1.1\r\n",
            text);
    }

    [Fact]
    public void SanitizeRequestLine_WhenAlreadyPercentEncoded_ShouldKeepUnchanged()
    {
        var line = Bytes("GET /GetLibUsersLX.asmx/GetUserInFoLX?n2=%E8%83%A1%E9%9C%87&n4=1 HTTP/1.1\r\n");

        Assert.Equal(line, RawRequestLineSanitizer.SanitizeRequestLine(line));
    }

    [Fact]
    public void SanitizeRequestLine_WhenPureAscii_ShouldKeepUnchanged()
    {
        var line = Bytes("GET /GetLibUsersLX.asmx/GetUserInFoLX?n1=2022020916&n4=1 HTTP/1.1\r\n");

        Assert.Equal(line, RawRequestLineSanitizer.SanitizeRequestLine(line));
    }

    [Fact]
    public void SanitizeRequestLine_WhenNoSpaces_ShouldKeepUnchanged()
    {
        var line = new byte[] { 0x47, 0x45, 0x54, 0xE8, 0x83, 0xA1 };

        Assert.Equal(line, RawRequestLineSanitizer.SanitizeRequestLine(line));
    }

    [Theory]
    [InlineData("http://0.0.0.0:5003", "0.0.0.0", 5003)]
    [InlineData("http://*:5003", "0.0.0.0", 5003)]
    [InlineData("http://+:5003", "0.0.0.0", 5003)]
    [InlineData("http://127.0.0.1:5120", "127.0.0.1", 5120)]
    [InlineData("http://localhost:5000;https://localhost:5001", "127.0.0.1", 5000)]
    public void ParseFirst_ShouldResolveEndpoint(string urls, string expectedAddress, int expectedPort)
    {
        var endpoint = ListenAddressParser.ParseFirst(urls);

        Assert.NotNull(endpoint);
        Assert.Equal(expectedAddress, endpoint.Address.ToString());
        Assert.Equal(expectedPort, endpoint.Port);
    }

    [Fact]
    public void Resolve_ShouldAssignDistinctLoopbackInternalPort()
    {
        var options = TolerantFrontendOptions.Resolve(
            new ConfigurationBuilder().AddInMemoryCollection(
                new Dictionary<string, string?> { ["urls"] = "http://0.0.0.0:5003" }).Build());

        Assert.NotNull(options);
        Assert.Equal(5003, options.Public.Port);
        Assert.Equal("127.0.0.1", options.Internal.Address.ToString());
        Assert.NotEqual(options.Public.Port, options.Internal.Port);
    }

    private static byte[] Bytes(string text) => Encoding.ASCII.GetBytes(text);
}
