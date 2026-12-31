using Graduate.Leave.Adapter.Configuration;
using Graduate.Leave.Adapter.Services;
using Microsoft.Extensions.Options;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Application;

/// <summary>AdapterRequestValidator 参数校验与模式映射的职责测试。</summary>
public class AdapterRequestValidatorTests
{
    private const string ApiKey = "202112userInFoLX_Key";

    private static readonly AdapterRequestValidator Validator = new(
        Options.Create(new LeaveAdapterOptions { ApiKey = ApiKey }));

    [Theory]
    [InlineData("1", "normal")]
    [InlineData("2", "withoutThesis")]
    public void Validate_WhenKeyAndModeValid_ShouldReturnMode(string leaveMode, string expected)
        => Assert.Equal(expected, Validator.Validate(ApiKey, leaveMode));

    [Theory]
    [InlineData("wrong-key", "1")]
    [InlineData(null, "1")]
    [InlineData(ApiKey, "3")]
    [InlineData(ApiKey, null)]
    [InlineData(ApiKey, "")]
    public void Validate_WhenKeyOrModeInvalid_ShouldReturnNull(string? key, string? leaveMode)
        => Assert.Null(Validator.Validate(key, leaveMode));
}
