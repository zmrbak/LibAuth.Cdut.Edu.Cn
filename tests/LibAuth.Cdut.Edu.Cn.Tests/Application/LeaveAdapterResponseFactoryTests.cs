using Graduate.Leave.Adapter.Models;
using Graduate.Leave.Adapter.Services;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Application;

/// <summary>LeaveAdapterResponseFactory 各类响应构造与下游映射的职责测试。</summary>
public class LeaveAdapterResponseFactoryTests
{
    [Fact]
    public void ErrorFactories_ShouldReturnExpectedResultAndReason()
    {
        Assert.Equal(LeaveAdapterResponseFactory.ResultParamError, LeaveAdapterResponseFactory.ParamError().Result);
        Assert.Equal(LeaveAdapterResponseFactory.IllegalCharsReason, LeaveAdapterResponseFactory.ParamError().Msg.Reason);
        Assert.Equal(LeaveAdapterResponseFactory.ResultIpForbidden, LeaveAdapterResponseFactory.IpForbidden().Result);
        Assert.Equal(LeaveAdapterResponseFactory.ResultConnectionFailed, LeaveAdapterResponseFactory.ConnectionFailed().Result);
    }

    [Fact]
    public void FromDownstream_WhenNull_ShouldReturnConnectionFailed()
    {
        var response = LeaveAdapterResponseFactory.FromDownstream(null, "2021010085");

        Assert.Equal(LeaveAdapterResponseFactory.ResultConnectionFailed, response.Result);
        Assert.Equal("error:数据异常", response.Msg.Reason);
    }

    [Fact]
    public void FromDownstream_WhenApproved_ShouldMapApprovedFields()
    {
        var downstream = new GraduationDownstreamResponse(
            0, "正常", new GraduationDownstreamData("王岩", "2021010085", "博硕士研究生", true));

        var response = LeaveAdapterResponseFactory.FromDownstream(downstream, "2021010085");

        Assert.Equal(LeaveAdapterResponseFactory.ResultOk, response.Result);
        Assert.Equal("1", response.Msg.AgreedLx);
        Assert.Equal("2021010085", response.Msg.StuNumber);
        Assert.Equal("王岩", response.Msg.StuName);
        Assert.Equal("已办自助离校", response.Msg.Reason);
    }

    [Fact]
    public void FromDownstream_WhenRejected_ShouldPassThroughReasonAndFallbackReaderId()
    {
        var downstream = new GraduationDownstreamResponse(
            1, "LSP 中未检索到学工号", new GraduationDownstreamData("", "", "", false));

        var response = LeaveAdapterResponseFactory.FromDownstream(downstream, "20210100851");

        Assert.Equal("0", response.Msg.AgreedLx);
        Assert.Equal("LSP 中未检索到学工号", response.Msg.Reason);
        Assert.Equal("20210100851", response.Msg.StuNumber);
    }
}
