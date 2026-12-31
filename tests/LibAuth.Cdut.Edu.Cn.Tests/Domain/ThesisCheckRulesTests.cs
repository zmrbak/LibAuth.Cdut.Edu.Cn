using LibAuth.Cdut.Edu.Cn.Domain.Graduation;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Domain;

/// <summary>论文系统四阶段短路判定测试：查不到人 → 姓名不匹配 → 非「已审核」→ 正常。</summary>
public class ThesisCheckRulesTests
{
    private const string ReaderId = "202510130308";
    private const string Name = "张三";

    private static ThesisSubmission Thesis(
        string? status = ThesisStatus.Approved,
        string? pstuNumber = ReaderId,
        string? pstuZhName = Name) => new(status, pstuNumber, pstuZhName);

    [Fact]
    public void FirstFailure_WhenQueryFailed_ShouldReturnExceptionReason()
    {
        Assert.Equal(ThesisCheckRules.QueryFailedReason, ThesisCheckRules.FirstFailure(null, Name, ReaderId));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void FirstFailure_WhenStatusEmpty_ShouldReturnExceptionReason(string? status)
    {
        Assert.Equal(ThesisCheckRules.QueryFailedReason, ThesisCheckRules.FirstFailure(Thesis(status), Name, ReaderId));
    }

    [Fact]
    public void FirstFailure_WhenNoRecord_ShouldReportNotFound()
    {
        // 查不到人优先短路，即使姓名为空也不再判姓名/状态。
        var result = ThesisCheckRules.FirstFailure(Thesis(ThesisStatus.NoRecord, ReaderId, string.Empty), Name, ReaderId);
        Assert.Equal($"论文系统中未找到 {Name}({ReaderId}) 的信息", result);
    }

    [Theory]
    [InlineData("未提交")]
    [InlineData("已提交未审核")]
    [InlineData("无上传论文权限")]
    [InlineData("其它未知状态")]
    public void FirstFailure_WhenStatusNotApproved_ShouldRequireApproved(string status)
    {
        Assert.Equal($"论文提交状态：{status}（须已审核）", ThesisCheckRules.FirstFailure(Thesis(status), Name, ReaderId));
    }

    [Fact]
    public void FirstFailure_WhenNameMismatch_ShouldShortCircuitBeforeStatus()
    {
        // 查到了但姓名不匹配，优先于「非已审核」返回。
        var result = ThesisCheckRules.FirstFailure(Thesis(ThesisStatus.NotSubmitted, ReaderId, "李四"), Name, ReaderId);
        Assert.Equal($"论文系统姓名(李四)与姓名({Name})不一致。", result);
    }

    [Fact]
    public void FirstFailure_WhenApprovedAndNameMatches_ShouldReturnNull()
    {
        Assert.Null(ThesisCheckRules.FirstFailure(Thesis(), Name, ReaderId));
    }
}
