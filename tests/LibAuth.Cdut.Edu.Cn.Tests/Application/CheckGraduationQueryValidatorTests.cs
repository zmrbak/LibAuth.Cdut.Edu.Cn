using LibAuth.Cdut.Edu.Cn.Application.Graduation;
using LibAuth.Cdut.Edu.Cn.Domain.Graduation;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Application;

/// <summary>毕业离校审核查询自动校验器测试（ReaderId、Name、Mode）。</summary>
public class CheckGraduationQueryValidatorTests
{
    private static CheckGraduationQueryValidator CreateValidator() => new();

    private static CheckGraduationQuery ValidQuery(
        string? readerId = "202510130308",
        string? name = "张三",
        GraduationModeType mode = GraduationModeType.Normal) =>
        new(readerId, name, mode);

    [Fact]
    public void Validate_WithValidInput_ShouldPass()
    {
        Assert.True(CreateValidator().Validate(ValidQuery()).IsValid);
    }

    [Theory]
    [InlineData(GraduationModeType.Normal)]
    [InlineData(GraduationModeType.WithoutThesis)]
    public void Validate_WithValidMode_ShouldPass(GraduationModeType mode)
    {
        Assert.True(CreateValidator().Validate(ValidQuery(mode: mode)).IsValid);
    }

    [Fact]
    public void Validate_WithDefaultMode_ShouldPass()
    {
        Assert.True(CreateValidator().Validate(new CheckGraduationQuery("202510130308", "张三")).IsValid);
    }

    [Fact]
    public void Validate_WithUndefinedMode_ShouldFail()
    {
        Assert.False(CreateValidator().Validate(ValidQuery(mode: (GraduationModeType)99)).IsValid);
    }

    [Theory]
    [InlineData("123")]
    [InlineData("")]
    [InlineData(null)]
    public void Validate_WithTooShortReaderId_ShouldFail(string? readerId)
    {
        Assert.False(CreateValidator().Validate(ValidQuery(readerId: readerId)).IsValid);
    }

    [Fact]
    public void Validate_WithTooLongReaderId_ShouldFail()
    {
        Assert.False(CreateValidator().Validate(ValidQuery(readerId: new string('1', 41))).IsValid);
    }

    [Fact]
    public void Validate_WithTooLongName_ShouldFail()
    {
        Assert.False(CreateValidator().Validate(ValidQuery(name: new string('张', 81))).IsValid);
    }

    [Fact]
    public void Validate_WithSpecialCharacters_ShouldPassLengthCheckOnly()
    {
        // 含反斜杠/引号的读者编号按原始长度校验。
        Assert.True(CreateValidator().Validate(ValidQuery(readerId: @"2025\1013'08")).IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WithMissingName_ShouldFail(string? name)
    {
        Assert.False(CreateValidator().Validate(ValidQuery(name: name)).IsValid);
    }
}
