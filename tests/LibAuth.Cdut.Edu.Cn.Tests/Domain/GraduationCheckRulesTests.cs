using LibAuth.Cdut.Edu.Cn.Domain.Common;
using LibAuth.Cdut.Edu.Cn.Domain.Graduation;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Domain;

/// <summary>离校审核纯领域规则测试（欠书/欠赔款、姓名一致性）。</summary>
public class GraduationCheckRulesTests
{
    private const string StuNumber = "202510130308";

    private static GraduationReader Reader(
        string name = "张三",
        string stuClass = "本专科生",
        int bookMoney = 0,
        int bookCount = 0,
        string remark = "") =>
        new(StuNumber, name, stuClass, bookMoney, bookCount, remark, null);

    [Fact]
    public void Evaluate_WhenNoDebtAndNameMatches_ShouldAgree()
    {
        var result = GraduationCheckRules.Evaluate(Reader(), "张三");

        Assert.True(result.IsApproved);
        Assert.Equal(string.Empty, result.Reason);
    }

    [Fact]
    public void Evaluate_WithUnreturnedBooksAndFine_ShouldRejectWithReasons()
    {
        var result = GraduationCheckRules.Evaluate(Reader(bookMoney: 15, bookCount: 2), "张三");

        Assert.False(result.IsApproved);
        Assert.Equal("有2本书未归还。欠赔款15元。", result.Reason);
    }

    [Fact]
    public void Evaluate_NameMismatch_ShouldReject()
    {
        var result = GraduationCheckRules.Evaluate(Reader(name: "张三"), "李四");

        Assert.False(result.IsApproved);
        Assert.Equal(GraduationCheckRules.NameMismatchReason, result.Reason);
    }

    [Fact]
    public void Evaluate_WhenReaderNotFound_ShouldReject()
    {
        var result = GraduationCheckRules.Evaluate(null, "张三");

        Assert.False(result.IsApproved);
        Assert.Equal(GraduationCheckRules.ReaderNotFoundReason, result.Reason);
    }

    [Theory]
    [InlineData(null, "1")]
    [InlineData("", "1")]
    [InlineData("1", "1")]
    [InlineData("2", "2")]
    public void GraduationMode_Parse_ShouldNormalize(string? raw, string expected)
    {
        Assert.Equal(expected, GraduationMode.Parse(raw).Value);
    }

    [Theory]
    [InlineData("3")]
    [InlineData("checkStuNum")]
    [InlineData("0")]
    [InlineData("abc")]
    public void GraduationMode_Parse_WithUnsupportedMode_ShouldThrow(string raw)
    {
        Assert.Throws<DomainException>(() => GraduationMode.Parse(raw));
    }
}
