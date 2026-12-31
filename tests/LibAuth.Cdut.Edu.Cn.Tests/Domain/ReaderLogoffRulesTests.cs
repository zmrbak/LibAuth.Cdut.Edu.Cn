using LibAuth.Cdut.Edu.Cn.Domain.Graduation;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Domain;

public class ReaderLogoffRulesTests
{
    [Theory]
    [InlineData("0", "01")]
    [InlineData("0", "02")]
    [InlineData(" 0 ", " 02 ")]
    public void Interpret_WhenRetflagZero_ShouldSucceed(string retflag, string message)
    {
        var (ok, reason) = ReaderLogoffRules.Interpret(retflag, message);
        Assert.True(ok);
        Assert.Null(reason);
    }

    [Theory]
    [InlineData("1", "11", "读者信息不存在")]
    [InlineData("1", "12", "读者已注销")]
    [InlineData("1", "13", "读者有欠款未处理")]
    [InlineData("1", "14", "读者有在借图书未还")]
    [InlineData("1", "15", "注销参数不正确")]
    [InlineData("1", "1314", "读者有欠款未处理且有在借图书未还")]
    [InlineData("1", "999", "读者证注销失败")]
    [InlineData(null, null, "读者证注销失败")]
    public void Interpret_WhenFailure_ShouldMapReason(string? retflag, string? message, string expected)
    {
        var (ok, reason) = ReaderLogoffRules.Interpret(retflag, message);
        Assert.False(ok);
        Assert.Equal(expected, reason);
    }
}
