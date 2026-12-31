using System.Text.RegularExpressions;
using LibAuth.Cdut.Edu.Cn.Application.Common;
using LibAuth.Cdut.Edu.Cn.Application.Graduation;
using LibAuth.Cdut.Edu.Cn.Application.Readers;
using LibAuth.Cdut.Edu.Cn.Domain.Graduation;
using LibAuth.Cdut.Edu.Cn.Domain.Readers;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Graduation;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Application;

/// <summary>
/// 离校审核处理器测试（学生与欠费数据来自 LSP 网关替身，响应采用云图统一格式 code/msg/data）。
/// 参数校验由 <see cref="CheckGraduationQueryValidator"/> 自动执行。
/// </summary>
public class CheckGraduationQueryHandlerTests
{

    private static CheckGraduationQueryHandler CreateHandler(
        ReaderInfoQueryResult? lspResult = null,
        UserLoanDetailQueryResult? loanResult = null,
        Exception? lspException = null,
        StubUserLoanDetailGateway? loanGateway = null,
        StubReaderLogoffGateway? logoffGateway = null,
        StubThesisSubmissionGateway? thesisGateway = null,
        StubReaderExtendFieldGateway? extendFieldGateway = null,
        StubReaderCacheInvalidator? cacheInvalidator = null,
        StubReaderInfoGateway? infoGateway = null)
    {
        var gateway = infoGateway ?? new StubReaderInfoGateway(lspResult, lspException);
        loanGateway ??= new StubUserLoanDetailGateway(loanResult);
        logoffGateway ??= new StubReaderLogoffGateway();
        thesisGateway ??= new StubThesisSubmissionGateway();
        extendFieldGateway ??= new StubReaderExtendFieldGateway();
        cacheInvalidator ??= new StubReaderCacheInvalidator();
        return new CheckGraduationQueryHandler(
            gateway,
            loanGateway,
            logoffGateway,
            thesisGateway,
            extendFieldGateway,
            new PlaceholderGraduationReaderRepository(),
            cacheInvalidator);
    }

    private static ReaderInfoQueryResult Student(string name = "张三", string userGroup = "本科生", string patronStatus = "1") =>
        new(true, 0, "操作成功", new ReaderInfoDto
        {
            AccountId = "202510130308",
            Name = name,
            UserGroupName = userGroup,
            PatronStatus = patronStatus
        });

    private static UserLoanDetailQueryResult Loan(int returnBookTotal = 0, decimal amountTotal = 0) =>
        new(true, 0, "操作成功", new UserLoanDetailDto
        {
            ReturnBookTotal = returnBookTotal,
            AmountTotal = amountTotal
        });

    [Fact]
    public async Task Handle_WhenLspReturnsNoData_ShouldReturnNotFoundReasonImmediately()
    {
        var loanGateway = new StubUserLoanDetailGateway();
        var thesisGateway = new StubThesisSubmissionGateway();
        var extendFieldGateway = new StubReaderExtendFieldGateway();
        var logoffGateway = new StubReaderLogoffGateway();
        var response = await CreateHandler(
                new ReaderInfoQueryResult(true, 0, "操作成功", null),
                loanGateway: loanGateway, thesisGateway: thesisGateway,
                extendFieldGateway: extendFieldGateway, logoffGateway: logoffGateway)
            .Handle(new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"), CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Failure, response.Code);
        Assert.False(response.Data!.Approved);
        Assert.Equal("202510130308", response.Data.ReaderId);
        Assert.Equal(GraduationCheckRules.ReaderNotFoundReason, response.Msg);
        // 未查到读者即短路返回，不查欠费/论文/扩展字段，不注销。
        Assert.Null(loanGateway.LastRequest);
        Assert.Null(thesisGateway.LastStudentNumber);
        Assert.Null(extendFieldGateway.LastQueryPrimaryId);
        Assert.Null(logoffGateway.LastRequest);
    }

    [Fact]
    public async Task Handle_WhenLspThrows_ShouldReturnServiceFailure()
    {
        var response = await CreateHandler(lspException: new LibspApiException("上游异常")).Handle(
            new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"),
            CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Failure, response.Code);
        Assert.Equal(GraduationMessages.ServiceFailure, response.Msg);
    }

    [Fact]
    public async Task Handle_WhenLoanDetailFails_ShouldReturnServiceFailure()
    {
        var response = await CreateHandler(Student(), new UserLoanDetailQueryResult(false, 0, "读者不存在！", null)).Handle(
            new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"),
            CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Failure, response.Code);
        Assert.Equal(GraduationMessages.ServiceFailure, response.Msg);
    }

    [Fact]
    public async Task Handle_WithNoDebtAndNoUnreturnedBooks_ShouldAgreeAndLogoff()
    {
        var loanGateway = new StubUserLoanDetailGateway();
        var logoffGateway = new StubReaderLogoffGateway();
        var cacheInvalidator = new StubReaderCacheInvalidator();
        var response = await CreateHandler(
                Student(), loanGateway: loanGateway, logoffGateway: logoffGateway, cacheInvalidator: cacheInvalidator)
            .Handle(
                new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"),
                CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Success, response.Code);
        Assert.Equal(GraduationResponseCodes.SuccessMessage, response.Msg);
        Assert.True(response.Data!.Approved);
        Assert.Equal("张三", response.Data.Name);
        Assert.Equal("本科生", response.Data.ReaderType);
        Assert.Equal((CredentialType.ReaderAccount, "202510130308"), loanGateway.LastRequest);
        Assert.Equal(("1", "202510130308", (string?)null), logoffGateway.LastRequest);
        // 写扩展字段与注销成功各失效一次。
        Assert.Equal(["202510130308", "202510130308"], cacheInvalidator.InvalidatedKeys);
    }

    [Fact]
    public async Task Handle_ShouldPassBasicInfoLibCodeToLogoff()
    {
        var student = Student();
        student.Data!.LibCode = "1234567890";
        var logoffGateway = new StubReaderLogoffGateway();
        var response = await CreateHandler(student, logoffGateway: logoffGateway).Handle(
            new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"), CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Success, response.Code);
        Assert.Equal(("1", "202510130308", "1234567890"), logoffGateway.LastRequest);
    }

    [Fact]
    public async Task Handle_WhenUseCacheFalse_ShouldPassToReaderAndExtendFieldQueries()
    {
        var infoGateway = new StubReaderInfoGateway(Student());
        var extendFieldGateway = new StubReaderExtendFieldGateway();
        var response = await CreateHandler(
                loanResult: Loan(), extendFieldGateway: extendFieldGateway, infoGateway: infoGateway)
            .Handle(new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三", UseCache: false),
                CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Success, response.Code);
        Assert.False(infoGateway.LastUseCache);
        // 写前查询扩展字段 + 写后展示查询，两次均透传 false。
        Assert.Equal([false, false], extendFieldGateway.QueryUseCacheValues);
    }

    [Fact]
    public async Task Handle_WhenNonGraduateLeavingSucceeds_ShouldWritePlainAutoLogoffContent()
    {
        var extendFieldGateway = new StubReaderExtendFieldGateway();
        var response = await CreateHandler(Student(), Loan(), extendFieldGateway: extendFieldGateway).Handle(
            new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"),
            CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Success, response.Code);
        Assert.True(response.Data!.Approved);
        Assert.Equal("202510130308", extendFieldGateway.LastQueryPrimaryId);
        Assert.NotNull(extendFieldGateway.LastUpdate);
        Assert.Equal(1, extendFieldGateway.LastUpdate!.Value.UserId);
        // 非博硕士研究生写「当前时间，自动注销」到注销状态(id=199)。
        var items = Assert.Single(extendFieldGateway.LastUpdate!.Value.Items);
        Assert.Equal(ExtendFieldParser.LogoffStatusExtendFieldId, items.ExtendFieldId);
        Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}，自动注销$", items.ExtendFieldContent);
    }

    [Theory]
    [InlineData(GraduationModeType.Normal, "自动注销(正常)")]
    [InlineData(GraduationModeType.WithoutThesis, "自动注销(非正常离校)")]
    public async Task Handle_WhenGraduateApproved_ShouldWriteModeSpecificContentToExtendField(
        GraduationModeType mode, string expectedSuffix)
    {
        var paperField = new ExtendFieldItem { Id = ExtendFieldParser.LogoffStatusExtendFieldId, Name = "注销状态", Content = "" };
        var extendFieldGateway = new StubReaderExtendFieldGateway(
            queryResult: new ReaderExtendFieldQueryResult(
                true, 0, "操作成功", new ReaderExtendFieldData { UserId = 1, TotalCount = 1, Items = [paperField] }));
        var logoffGateway = new StubReaderLogoffGateway();
        var response = await CreateHandler(
                Student(userGroup: "博硕士研究生"), Loan(),
                extendFieldGateway: extendFieldGateway, logoffGateway: logoffGateway)
            .Handle(new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三", Mode: mode), CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Success, response.Code);
        Assert.True(response.Data!.Approved);
        var items = Assert.Single(extendFieldGateway.LastUpdate!.Value.Items);
        Assert.Equal(ExtendFieldParser.LogoffStatusExtendFieldId, items.ExtendFieldId);
        Assert.Matches($@"^\d{{4}}-\d{{2}}-\d{{2}} \d{{2}}:\d{{2}}:\d{{2}}，{Regex.Escape(expectedSuffix)}$", items.ExtendFieldContent);
        // 展示查询在写之后，logoffStatus 反映刚写入的内容而非写入前的空值。
        Assert.Equal(items.ExtendFieldContent, response.Data!.LogoffStatus);
        Assert.NotNull(logoffGateway.LastRequest);
    }

    [Fact]
    public async Task Handle_WhenGraduateWithoutThesis_ShouldSkipThesisCheckAndWriteAbnormalContent()
    {
        // 非正常离校：博硕士研究生未检查论文（论文系统返回未提交也不阻塞），仍写扩展字段并注销。
        var thesisGateway = new StubThesisSubmissionGateway(status: ThesisStatus.NotSubmitted);
        var paperField = new ExtendFieldItem { Id = ExtendFieldParser.LogoffStatusExtendFieldId, Name = "注销状态", Content = "" };
        var extendFieldGateway = new StubReaderExtendFieldGateway(
            queryResult: new ReaderExtendFieldQueryResult(
                true, 0, "操作成功", new ReaderExtendFieldData { UserId = 1, TotalCount = 1, Items = [paperField] }));
        var response = await CreateHandler(
                Student(userGroup: "博硕士研究生"), Loan(),
                thesisGateway: thesisGateway, extendFieldGateway: extendFieldGateway)
            .Handle(new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三", Mode: GraduationModeType.WithoutThesis),
                CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Success, response.Code);
        Assert.True(response.Data!.Approved);
        Assert.Null(thesisGateway.LastStudentNumber);
        var items = Assert.Single(extendFieldGateway.LastUpdate!.Value.Items);
        Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}，自动注销\(非正常离校\)$", items.ExtendFieldContent);
    }

    [Fact]
    public async Task Handle_WhenGraduateExtendFieldWriteSucceeds_ShouldInvalidateCache()
    {
        var extendFieldGateway = new StubReaderExtendFieldGateway();
        var cacheInvalidator = new StubReaderCacheInvalidator();
        var response = await CreateHandler(
                Student(userGroup: "博硕士研究生"), Loan(),
                extendFieldGateway: extendFieldGateway, cacheInvalidator: cacheInvalidator)
            .Handle(new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"), CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Success, response.Code);
        Assert.Contains("202510130308", cacheInvalidator.InvalidatedKeys);
    }

    [Fact]
    public async Task Handle_WhenExtendFieldQueryFails_ShouldReturnConnectionFailedWithoutLogoff()
    {
        var extendFieldGateway = new StubReaderExtendFieldGateway(
            queryResult: new ReaderExtendFieldQueryResult(false, 0, "查询失败", null));
        var logoffGateway = new StubReaderLogoffGateway();
        var response = await CreateHandler(
            Student(), Loan(), logoffGateway: logoffGateway, extendFieldGateway: extendFieldGateway).Handle(
            new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"),
            CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Failure, response.Code);
        Assert.Equal("LSP 查询失败", response.Msg);
        Assert.Equal("张三", response.Data!.Name);
        Assert.Equal("202510130308", response.Data.ReaderId);
        Assert.Equal("本科生", response.Data.ReaderType);
        Assert.Null(extendFieldGateway.LastUpdate);
        // 扩展字段在前，失败时不应执行读者证注销。
        Assert.Null(logoffGateway.LastRequest);
    }

    [Fact]
    public async Task Handle_WhenExtendFieldUpdateFails_ShouldReturnConnectionFailedWithoutLogoff()
    {
        var extendFieldGateway = new StubReaderExtendFieldGateway(
            updateResult: new ReaderExtendFieldUpdateResult(false, 0, "写入失败"));
        var logoffGateway = new StubReaderLogoffGateway();
        var response = await CreateHandler(
                Student(userGroup: "博硕士研究生"), Loan(),
                extendFieldGateway: extendFieldGateway, logoffGateway: logoffGateway)
            .Handle(new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"), CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Failure, response.Code);
        Assert.Equal("LSP 写入失败", response.Msg);
        // 扩展字段写入失败即报错返回，不执行注销。
        Assert.Single(extendFieldGateway.LastUpdate!.Value.Items);
        Assert.Null(logoffGateway.LastRequest);
    }

    [Fact]
    public async Task Handle_WhenExtendFieldUpdateReturnsNoMessageAvailable_ShouldFailWithChineseReasonWithoutLogoff()
    {
        var extendFieldGateway = new StubReaderExtendFieldGateway(
            updateResult: new ReaderExtendFieldUpdateResult(false, 405, "No message available"));
        var logoffGateway = new StubReaderLogoffGateway();
        var response = await CreateHandler(
                Student(userGroup: "博硕士研究生"), Loan(),
                extendFieldGateway: extendFieldGateway, logoffGateway: logoffGateway)
            .Handle(new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"), CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Failure, response.Code);
        Assert.False(response.Data!.Approved);
        Assert.Equal("LSP 读者扩展字段写入失败", response.Msg);
        Assert.Null(logoffGateway.LastRequest);
    }

    [Fact]
    public async Task Handle_WhenLogoffFailsWithReason_ShouldReturnConnectionFailed()
    {
        var logoffGateway = new StubReaderLogoffGateway(
            new ReaderLogoffResult(true, 0, "查询成功", new ReaderLogoffData { Retflag = "1", Message = "13" }));
        var extendFieldGateway = new StubReaderExtendFieldGateway();
        var cacheInvalidator = new StubReaderCacheInvalidator();
        var response = await CreateHandler(
                Student(), Loan(), logoffGateway: logoffGateway,
                extendFieldGateway: extendFieldGateway, cacheInvalidator: cacheInvalidator)
            .Handle(
                new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"),
                CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Failure, response.Code);
        Assert.Equal("LSP 读者有欠款未处理", response.Msg);
        Assert.Equal("张三", response.Data!.Name);
        Assert.Equal("202510130308", response.Data.ReaderId);
        Assert.Equal("本科生", response.Data.ReaderType);
        // 扩展字段在前，注销失败时扩展字段已写入并失效缓存一次，注销失败不再额外失效。
        Assert.NotNull(extendFieldGateway.LastUpdate);
        Assert.Equal(["202510130308"], cacheInvalidator.InvalidatedKeys);
    }

    [Fact]
    public async Task Handle_WithUnreturnedBooksAndFine_ShouldReturnErrorImmediately()
    {
        var logoffGateway = new StubReaderLogoffGateway();
        var thesisGateway = new StubThesisSubmissionGateway();
        var extendFieldGateway = new StubReaderExtendFieldGateway();
        var response = await CreateHandler(
                Student(), Loan(returnBookTotal: 2, amountTotal: 15.5m),
                logoffGateway: logoffGateway, thesisGateway: thesisGateway, extendFieldGateway: extendFieldGateway)
            .Handle(new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"), CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Failure, response.Code);
        Assert.False(response.Data!.Approved);
        Assert.Equal("张三", response.Data.Name);
        Assert.Equal("202510130308", response.Data.ReaderId);
        Assert.Equal("本科生", response.Data.ReaderType);
        Assert.Equal("有2本书未归还。欠赔款16元。", response.Msg);
        // 欠费/未还书即报错返回，不查论文、不写扩展字段、不注销；但仍查询扩展字段以展示 logoffStatus。
        Assert.Null(thesisGateway.LastStudentNumber);
        Assert.Equal("202510130308", extendFieldGateway.LastQueryPrimaryId);
        Assert.Null(extendFieldGateway.LastUpdate);
        Assert.Null(logoffGateway.LastRequest);
    }

    [Fact]
    public async Task Handle_WithFine_ShouldExtractLogoffStatusAndKeepThesisExtendField()
    {
        var paperField = new ExtendFieldItem { Id = 198, Name = "论文提交状态", Content = "已审核" };
        var other = new ExtendFieldItem { Id = 200, Name = "其它", Content = "keep" };
        var logoffContent = "2026-12-30 16:22:18，自动注销(正常)";
        var fields = new List<ExtendFieldItem>
        {
            new() { Id = 199, Name = "注销状态", Content = logoffContent },
            paperField,
            other
        };
        var extendFieldGateway = new StubReaderExtendFieldGateway(
            queryResult: new ReaderExtendFieldQueryResult(
                true, 0, "操作成功", new ReaderExtendFieldData { UserId = 1, TotalCount = 3, Items = fields }));

        var response = await CreateHandler(
                Student(userGroup: "博硕士研究生"), Loan(amountTotal: 15.5m), extendFieldGateway: extendFieldGateway)
            .Handle(
                new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"),
                CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Failure, response.Code);
        Assert.Equal("欠赔款16元。", response.Msg);
        Assert.False(response.Data!.Approved);
        Assert.Equal(logoffContent, response.Data.LogoffStatus);
        // 仅剔除 id=199，id=198「论文提交状态」回归 extendFields 正常展示。
        Assert.Equal([paperField, other], response.Data.ExtendFields);
        Assert.Equal("202510130308", extendFieldGateway.LastQueryPrimaryId);
    }

    [Fact]
    public async Task Handle_WithOnlyLogoffStatusExtendField_ShouldOmitExtendFields()
    {
        var fields = new List<ExtendFieldItem>
        {
            new() { Id = 199, Name = "注销状态", Content = "" }
        };
        var extendFieldGateway = new StubReaderExtendFieldGateway(
            queryResult: new ReaderExtendFieldQueryResult(
                true, 0, "操作成功", new ReaderExtendFieldData { UserId = 1, TotalCount = 1, Items = fields }));

        var response = await CreateHandler(
                Student(userGroup: "博硕士研究生"), Loan(amountTotal: 15.5m), extendFieldGateway: extendFieldGateway)
            .Handle(
                new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"),
                CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Failure, response.Code);
        Assert.Equal(string.Empty, response.Data!.LogoffStatus);
        Assert.Null(response.Data.ExtendFields);
    }

    [Fact]
    public async Task Handle_WhenExtendFieldQueryThrows_ShouldDegradeToNoExtendFields()
    {
        var extendFieldGateway = new StubReaderExtendFieldGateway(
            exception: new LibspApiException("扩展字段异常"));

        // 博硕士研究生走展示用扩展字段查询；欠费分支不走写扩展字段流程，查询异常时降级为空。
        var response = await CreateHandler(
                Student(userGroup: "博硕士研究生"), Loan(amountTotal: 15.5m), extendFieldGateway: extendFieldGateway)
            .Handle(
                new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"),
                CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Failure, response.Code);
        Assert.Equal("欠赔款16元。", response.Msg);
        Assert.Null(response.Data!.ExtendFields);
        Assert.Null(response.Data.LogoffStatus);
    }

    [Theory]
    [InlineData("本专科生")]
    [InlineData("本科生")]
    [InlineData("教职工")]
    [InlineData("教职工（验证）")]
    public async Task Handle_WhenReaderTypeNotGraduate_ShouldDisplayLogoffStatus(string userGroup)
    {
        var logoffContent = "2026-12-30 16:22:18，自动注销";
        var logoffField = new ExtendFieldItem { Id = 199, Name = "注销状态", Content = logoffContent };
        var other = new ExtendFieldItem { Id = 200, Name = "其它", Content = "keep" };
        var fields = new List<ExtendFieldItem>
        {
            new() { Id = 198, Name = "论文提交状态", Content = "未提交" },
            logoffField,
            other
        };
        var extendFieldGateway = new StubReaderExtendFieldGateway(
            queryResult: new ReaderExtendFieldQueryResult(
                true, 0, "操作成功", new ReaderExtendFieldData { UserId = 1, TotalCount = 3, Items = fields }));

        // 欠款早退分支不写扩展字段，但仍查询并展示 logoffStatus。
        var response = await CreateHandler(
                Student(userGroup: userGroup), Loan(amountTotal: 15.5m), extendFieldGateway: extendFieldGateway)
            .Handle(
                new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"),
                CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Failure, response.Code);
        Assert.Equal("欠赔款16元。", response.Msg);
        Assert.Equal(logoffContent, response.Data!.LogoffStatus);
        Assert.Equal([fields[0], other], response.Data.ExtendFields);
        Assert.Equal("202510130308", extendFieldGateway.LastQueryPrimaryId);
        Assert.Null(extendFieldGateway.LastUpdate);
    }

    [Fact]
    public async Task Handle_WithOnlyUnreturnedBooks_ShouldReturnError()
    {
        var response = await CreateHandler(Student(), Loan(returnBookTotal: 1)).Handle(
            new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"),
            CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Failure, response.Code);
        Assert.Equal("有1本书未归还。", response.Msg);
    }

    [Fact]
    public async Task Handle_WithOnlyFine_ShouldReturnError()
    {
        var response = await CreateHandler(Student(), Loan(amountTotal: 0.06m)).Handle(
            new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"),
            CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Failure, response.Code);
        Assert.Equal("欠赔款1元。", response.Msg);
    }

    [Theory]
    [InlineData("本专科生")]
    [InlineData("本科生")]
    [InlineData("教职工")]
    [InlineData("教职工（验证）")]
    public async Task Handle_WhenReaderTypeNotGraduate_ShouldSkipThesisQuery(string userGroup)
    {
        var thesisGateway = new StubThesisSubmissionGateway(status: ThesisStatus.NotSubmitted);
        var response = await CreateHandler(
            Student(userGroup: userGroup), Loan(), thesisGateway: thesisGateway).Handle(
            new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"),
            CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Success, response.Code);
        Assert.True(response.Data!.Approved);
        Assert.Null(thesisGateway.LastStudentNumber);
    }

    [Theory]
    [InlineData(ThesisStatus.NotSubmitted, "未提交")]
    [InlineData(ThesisStatus.SubmittedPendingReview, "已提交未审核")]
    [InlineData(ThesisStatus.NoRecord, "论文系统中未找到 张三(202510130308) 的信息")]
    [InlineData(ThesisStatus.NoUploadPermission, "无上传论文权限")]
    [InlineData(null, "论文系统查询异常，请稍后重试")]
    public async Task Handle_WhenNonUndergraduateThesisNotApproved_ShouldRejectAndCarryStatus(
        string? status, string expectedInMsg)
    {
        var thesisGateway = new StubThesisSubmissionGateway(status: status);
        var response = await CreateHandler(
            Student(userGroup: "博硕士研究生"), Loan(), thesisGateway: thesisGateway).Handle(
            new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"),
            CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Failure, response.Code);
        Assert.False(response.Data!.Approved);
        Assert.Contains(expectedInMsg, response.Msg);
        Assert.Equal("202510130308", thesisGateway.LastStudentNumber);
    }

    [Fact]
    public async Task Handle_ShouldQueryThesisByRequestedReaderId()
    {
        // 请求 readerId 与读者库 AccountId 不同时，论文系统应按请求 readerId 查询。
        var thesisGateway = new StubThesisSubmissionGateway(status: ThesisStatus.Approved);
        var response = await CreateHandler(
                Student(name: "张三", userGroup: "博硕士研究生"), Loan(), thesisGateway: thesisGateway)
            .Handle(new CheckGraduationQuery(ReaderId: "CARD001", Name: "张三"), CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Success, response.Code);
        Assert.True(response.Data!.Approved);
        Assert.Equal("CARD001", thesisGateway.LastStudentNumber);
    }

    [Fact]
    public async Task Handle_WhenNonUndergraduateThesisApproved_ShouldAgreeAndLogoff()
    {
        var thesisGateway = new StubThesisSubmissionGateway(status: ThesisStatus.Approved);
        var logoffGateway = new StubReaderLogoffGateway();
        var response = await CreateHandler(
            Student(userGroup: "博硕士研究生"), Loan(), thesisGateway: thesisGateway, logoffGateway: logoffGateway).Handle(
            new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"),
            CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Success, response.Code);
        Assert.True(response.Data!.Approved);
        Assert.Equal("202510130308", thesisGateway.LastStudentNumber);
        Assert.NotNull(logoffGateway.LastRequest);
    }

    [Fact]
    public async Task Handle_WhenThesisNameMismatch_ShouldRejectWithoutLogoff()
    {
        // 查到了论文但姓名不匹配，优先短路，不放行、不注销。
        var thesisGateway = new StubThesisSubmissionGateway(
            status: ThesisStatus.Approved, pstuZhName: "李四");
        var logoffGateway = new StubReaderLogoffGateway();
        var response = await CreateHandler(
            Student(userGroup: "博硕士研究生"), Loan(), thesisGateway: thesisGateway, logoffGateway: logoffGateway).Handle(
            new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"),
            CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Failure, response.Code);
        Assert.False(response.Data!.Approved);
        Assert.Equal("论文系统姓名(李四)与姓名(张三)不一致。", response.Msg);
        Assert.Null(logoffGateway.LastRequest);
    }

    [Fact]
    public async Task Handle_WithModeWithoutThesis_ShouldSkipThesisQueryAndApprove()
    {
        // mode=2 非正常离校（如研究生结业）无需提交论文，即使论文未提交也放行且不查询论文。
        var thesisGateway = new StubThesisSubmissionGateway(status: ThesisStatus.NotSubmitted);
        var response = await CreateHandler(
            Student(userGroup: "博硕士研究生"), Loan(), thesisGateway: thesisGateway).Handle(
            new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三", Mode: GraduationModeType.WithoutThesis),
            CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Success, response.Code);
        Assert.True(response.Data!.Approved);
        Assert.Null(thesisGateway.LastStudentNumber);
    }

    [Fact]
    public async Task Handle_WhenNonUndergraduateThesisQueryFails_ShouldRejectWithStatusNote()
    {
        // 论文查询故障（返回 null）不放行，明确提示论文系统查询异常。
        var thesisGateway = new StubThesisSubmissionGateway(status: null);
        var response = await CreateHandler(
            Student(userGroup: "博硕士研究生"), Loan(), thesisGateway: thesisGateway).Handle(
            new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"),
            CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Failure, response.Code);
        Assert.False(response.Data!.Approved);
        Assert.Equal("论文系统查询异常，请稍后重试", response.Msg);
        Assert.Equal("202510130308", thesisGateway.LastStudentNumber);
    }

    [Fact]
    public async Task Handle_WhenLspStudentNameMismatch_ShouldRejectImmediately()
    {
        // 用博硕士研究生验证：即便属于需检查论文的类型，姓名不一致也立即短路返回。
        var loanGateway = new StubUserLoanDetailGateway();
        var thesisGateway = new StubThesisSubmissionGateway();
        var extendFieldGateway = new StubReaderExtendFieldGateway();
        var logoffGateway = new StubReaderLogoffGateway();
        var response = await CreateHandler(
                Student(name: "李四", userGroup: "博硕士研究生"),
                loanGateway: loanGateway, thesisGateway: thesisGateway,
                extendFieldGateway: extendFieldGateway, logoffGateway: logoffGateway)
            .Handle(new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"), CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Failure, response.Code);
        Assert.False(response.Data!.Approved);
        Assert.Equal(GraduationCheckRules.NameMismatchReason, response.Msg);
        Assert.Null(response.Data.LogoffStatus);
        Assert.Null(response.Data.ExtendFields);
        // 姓名不一致即短路返回，不查欠费/论文/扩展字段，不注销。
        Assert.Null(loanGateway.LastRequest);
        Assert.Null(thesisGateway.LastStudentNumber);
        Assert.Null(extendFieldGateway.LastQueryPrimaryId);
        Assert.Null(logoffGateway.LastRequest);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("注销")]
    public async Task Handle_WhenReaderIsCancelled_ShouldReturnDirectlyWithoutFurtherQueries(string status)
    {
        var cancelledStudent = Student(patronStatus: status);
        var loanGateway = new StubUserLoanDetailGateway();
        var thesisGateway = new StubThesisSubmissionGateway();
        var extendFieldGateway = new StubReaderExtendFieldGateway();
        var logoffGateway = new StubReaderLogoffGateway();
        var response = await CreateHandler(
                cancelledStudent, loanGateway: loanGateway, thesisGateway: thesisGateway,
                extendFieldGateway: extendFieldGateway, logoffGateway: logoffGateway)
            .Handle(new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"), CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Success, response.Code);
        Assert.Equal(GraduationResponseCodes.SuccessMessage, response.Msg);
        Assert.True(response.Data!.Approved);
        // 已注销即正常返回，不查欠费、不查论文、不写扩展字段、不注销。
        Assert.Null(loanGateway.LastRequest);
        Assert.Null(thesisGateway.LastStudentNumber);
        Assert.Null(extendFieldGateway.LastUpdate);
        Assert.Null(logoffGateway.LastRequest);
    }

    [Theory]
    [InlineData("教职工")]
    [InlineData("本专科生")]
    public async Task Handle_WhenReaderIsCancelled_ShouldDisplayExtendFieldsRegardlessOfReaderType(string userGroup)
    {
        var paperField = new ExtendFieldItem { Id = 198, Name = "论文提交状态", Content = "已审核" };
        var other = new ExtendFieldItem { Id = 200, Name = "其它", Content = "keep" };
        var logoffContent = "2026-12-30 16:22:18，自动注销(正常)";
        var fields = new List<ExtendFieldItem>
        {
            new() { Id = 199, Name = "注销状态", Content = logoffContent },
            paperField,
            other
        };
        var extendFieldGateway = new StubReaderExtendFieldGateway(
            queryResult: new ReaderExtendFieldQueryResult(
                true, 0, "操作成功", new ReaderExtendFieldData { UserId = 1, TotalCount = 3, Items = fields }));

        var response = await CreateHandler(
                Student(userGroup: userGroup, patronStatus: "0"),
                extendFieldGateway: extendFieldGateway)
            .Handle(new CheckGraduationQuery(ReaderId: "202510130308", Name: "张三"), CancellationToken.None);

        Assert.Equal(GraduationResponseCodes.Success, response.Code);
        Assert.True(response.Data!.Approved);
        Assert.Equal(logoffContent, response.Data.LogoffStatus);
        Assert.Equal([paperField, other], response.Data.ExtendFields);
        Assert.Equal("202510130308", extendFieldGateway.LastQueryPrimaryId);
        Assert.Null(extendFieldGateway.LastUpdate);
    }

    private sealed class StubReaderInfoGateway(
        ReaderInfoQueryResult? result = null,
        Exception? exception = null) : IReaderInfoGateway
    {
        public ReaderQuery? LastQuery { get; private set; }
        public bool? LastUseCache { get; private set; }

        public Task<ReaderInfoQueryResult> GetBasicInfoAsync(
            ReaderQuery query,
            CancellationToken cancellationToken = default,
            bool useCache = true)
        {
            LastQuery = query;
            LastUseCache = useCache;
            if (exception is not null)
            {
                throw exception;
            }

            return Task.FromResult(result ?? new ReaderInfoQueryResult(true, 0, "操作成功", null));
        }
    }

    private sealed class StubUserLoanDetailGateway(UserLoanDetailQueryResult? result = null) : IUserLoanDetailGateway
    {
        public (CredentialType UserIdType, string PrimaryId)? LastRequest { get; private set; }

        public Task<UserLoanDetailQueryResult> GetAsync(
            CredentialType userIdType,
            string primaryId,
            CancellationToken cancellationToken = default)
        {
            LastRequest = (userIdType, primaryId);
            return Task.FromResult(result ?? new UserLoanDetailQueryResult(true, 0, "操作成功", new UserLoanDetailDto()));
        }
    }

    private sealed class StubReaderLogoffGateway(ReaderLogoffResult? result = null) : IReaderLogoffGateway
    {
        public (string Redrflag, string PrimaryId, string? LibCode)? LastRequest { get; private set; }

        public Task<ReaderLogoffResult> LogoffAsync(
            string redrflag,
            string primaryId,
            string? libCode = null,
            CancellationToken cancellationToken = default)
        {
            LastRequest = (redrflag, primaryId, libCode);
            return Task.FromResult(result ?? new ReaderLogoffResult(
                true, 0, "操作成功", new ReaderLogoffData { Retflag = "0", Message = "02" }));
        }
    }

    private sealed class StubThesisSubmissionGateway(
        string? status = ThesisStatus.Approved,
        string? pstuNumber = "202510130308",
        string? pstuZhName = "张三") : IThesisSubmissionGateway
    {
        public string? LastStudentNumber { get; private set; }

        public Task<ThesisSubmission?> GetSubmissionAsync(
            string studentNumber,
            CancellationToken cancellationToken = default)
        {
            LastStudentNumber = studentNumber;
            return Task.FromResult<ThesisSubmission?>(
                status is null ? null : new ThesisSubmission(status, pstuNumber, pstuZhName));
        }
    }

    private sealed class StubReaderExtendFieldGateway(
        ReaderExtendFieldQueryResult? queryResult = null,
        ReaderExtendFieldUpdateResult? updateResult = null,
        Exception? exception = null) : IReaderExtendFieldGateway
    {
        public string? LastQueryPrimaryId { get; private set; }
        public List<bool> QueryUseCacheValues { get; } = [];
        public (int UserId, IReadOnlyList<ExtendFieldUpdateItem> Items)? LastUpdate { get; private set; }

        public Task<ReaderExtendFieldQueryResult> QueryAsync(
            string primaryId,
            CancellationToken cancellationToken = default,
            bool useCache = true)
        {
            LastQueryPrimaryId = primaryId;
            QueryUseCacheValues.Add(useCache);
            if (exception is not null)
            {
                throw exception;
            }

            return Task.FromResult(queryResult ?? new ReaderExtendFieldQueryResult(
                true, 0, "操作成功", new ReaderExtendFieldData { UserId = 1, TotalCount = 0, Items = [] }));
        }

        public Task<ReaderExtendFieldUpdateResult> UpdateAsync(
            int userId,
            IReadOnlyList<ExtendFieldUpdateItem> items,
            CancellationToken cancellationToken = default)
        {
            LastUpdate = (userId, items);
            // 模拟 LSP 持久化，使后续展示查询能读到刚写入的内容。
            if (queryResult?.Data?.Items is { } stored)
            {
                foreach (var item in items)
                {
                    var target = stored.FirstOrDefault(x => x.Id == item.ExtendFieldId);
                    if (target is not null)
                    {
                        target.Content = item.ExtendFieldContent;
                    }
                }
            }

            return Task.FromResult(updateResult ?? new ReaderExtendFieldUpdateResult(true, 0, "操作成功"));
        }
    }

    private sealed class StubReaderCacheInvalidator : IReaderCacheInvalidator
    {
        public List<string> InvalidatedKeys { get; } = [];

        public void Invalidate(string userKey) => InvalidatedKeys.Add(userKey);
    }
}
