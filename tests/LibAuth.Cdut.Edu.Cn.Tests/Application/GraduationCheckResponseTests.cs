using LibAuth.Cdut.Edu.Cn.Application.Common;
using System.Text.Encodings.Web;
using System.Text.Json;
using LibAuth.Cdut.Edu.Cn.Application.Graduation;
using LibAuth.Cdut.Edu.Cn.Domain.Graduation;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Application;

/// <summary>离校审核接口 JSON 形状测试（采用统一结构 code/msg/data）。</summary>
public class GraduationCheckResponseTests
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    [Fact]
    public void InvalidParamsResponse_ShouldMatchYunTuErrorJson()
    {
        var response = new ApiResponse<object?>(400, GraduationMessages.InvalidParams, null);

        var json = JsonSerializer.Serialize(response, Options);

        Assert.Equal(
            "{\"code\":400,\"msg\":\"参数不足或参数异常\",\"data\":null}",
            json);
    }

    [Fact]
    public void AuditDetailResponse_ShouldCarryFieldsInDataWithoutDuplicateReason()
    {
        var detail = new GraduationCheckDto("赵庆明", "10201401498", "教职工", Approved: false);
        var response = new ApiResponse<GraduationCheckDto>(GraduationResponseCodes.Failure, "有8本书未归还。", detail);

        var json = JsonSerializer.Serialize(response, Options);

        Assert.Equal(
            "{\"code\":1,\"msg\":\"有8本书未归还。\",\"data\":{\"name\":\"赵庆明\",\"readerId\":\"10201401498\",\"readerType\":\"教职工\",\"approved\":false}}",
            json);
    }

    [Fact]
    public void AuditDetailResponse_ShouldEmitLogoffStatusOnlyWhenPresent()
    {
        var withStatus = new GraduationCheckDto("赵庆明", "10201401498", "教职工", false, LogoffStatus: "未提交");
        var json = JsonSerializer.Serialize(
            new ApiResponse<GraduationCheckDto>(GraduationResponseCodes.Failure, "论文提交状态：未提交（须已审核）", withStatus),
            Options);
        Assert.Contains("\"logoffStatus\":\"未提交\"", json);
        Assert.DoesNotContain("extendFields", json);

        var withoutStatus = new GraduationCheckDto("赵庆明", "10201401498", "教职工", false);
        var json2 = JsonSerializer.Serialize(
            new ApiResponse<GraduationCheckDto>(GraduationResponseCodes.Failure, "有8本书未归还。", withoutStatus),
            Options);
        Assert.DoesNotContain("logoffStatus", json2);
        Assert.DoesNotContain("extendFields", json2);
    }

    [Theory]
    [InlineData("{\"readerId\":\"202510130308\",\"name\":\"张三\",\"mode\":\"normal\"}", GraduationModeType.Normal)]
    [InlineData("{\"readerId\":\"202510130308\",\"name\":\"张三\",\"mode\":\"withoutThesis\"}", GraduationModeType.WithoutThesis)]
    [InlineData("{\"readerId\":\"202510130308\",\"name\":\"张三\",\"mode\":\"1\"}", GraduationModeType.Normal)]
    [InlineData("{\"readerId\":\"202510130308\",\"name\":\"张三\",\"mode\":\"2\"}", GraduationModeType.WithoutThesis)]
    [InlineData("{\"readerId\":\"202510130308\",\"name\":\"张三\",\"mode\":2}", GraduationModeType.WithoutThesis)]
    [InlineData("{\"readerId\":\"202510130308\",\"name\":\"张三\",\"mode\":\"\"}", GraduationModeType.Normal)]
    [InlineData("{\"readerId\":\"202510130308\",\"name\":\"张三\",\"mode\":null}", GraduationModeType.Normal)]
    [InlineData("{\"readerId\":\"202510130308\",\"name\":\"张三\"}", GraduationModeType.Normal)]
    public void UpdateGraduationRequest_ShouldDeserializeMode(string body, GraduationModeType expectedMode)
    {
        var request = JsonSerializer.Deserialize<UpdateGraduationRequest>(body, Options);

        Assert.NotNull(request);
        Assert.Equal("202510130308", request!.ReaderId);
        Assert.Equal("张三", request.Name);
        Assert.Equal(expectedMode, request.Mode);
    }

    [Theory]
    [InlineData("{\"readerId\":\"202510130308\",\"name\":\"张三\",\"mode\":\"3\"}")]
    [InlineData("{\"readerId\":\"202510130308\",\"name\":\"张三\",\"mode\":\"unknown\"}")]
    public void UpdateGraduationRequest_WithUnsupportedMode_ShouldFailDeserialization(string body)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<UpdateGraduationRequest>(body, Options));
    }
}
