using System.Text.Json;
using LibAuth.Cdut.Edu.Cn.Application.Common;
using LibAuth.Cdut.Edu.Cn.Application.Readers;
using LibAuth.Cdut.Edu.Cn.Application.Readers.Queries.GetReaderDetail;
using LibAuth.Cdut.Edu.Cn.Domain.Graduation;
using LibAuth.Cdut.Edu.Cn.Domain.Readers;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Application;

/// <summary>详细读者信息查询测试：按账号 + containAttr=true 查询 LSP 基础信息与扩展字段列表。</summary>
public class GetReaderDetailQueryHandlerTests
{
    private static GetReaderDetailQueryHandler CreateHandler(
        ReaderInfoQueryResult? lspResult = null,
        Exception? lspException = null,
        StubReaderInfoGateway? gateway = null,
        StubReaderExtendFieldGateway? extendFieldGateway = null,
        StubThesisInfoGateway? thesisGateway = null)
    {
        gateway ??= new StubReaderInfoGateway(lspResult, lspException);
        extendFieldGateway ??= new StubReaderExtendFieldGateway();
        thesisGateway ??= new StubThesisInfoGateway();
        return new GetReaderDetailQueryHandler(
            gateway, extendFieldGateway, thesisGateway, NullLogger<GetReaderDetailQueryHandler>.Instance);
    }

    private static GetReaderDetailQuery Query(string? readerId = "202510130308") => new(readerId);

    private static ReaderInfoDto SampleInfo() => new()
    {
        UserId = 212024,
        AccountId = "10201401498",
        UserBarcode = "D3064A01",
        Name = "张三",
        UserGroupName = "本科生",
        UserAttrs = new ReaderAttributesDto(),
        UserAddresses = [new ReaderAddressDto()]
    };

    [Fact]
    public async Task Handle_ShouldQueryByAccountWithContainAttrAndExtendFieldsByAccountId()
    {
        var info = SampleInfo();
        var fields = new List<ExtendFieldItem>
        {
            new() { Id = 200, Name = "其它扩展字段", Content = "value" }
        };
        var gateway = new StubReaderInfoGateway(new ReaderInfoQueryResult(true, 0, "操作成功", info));
        var extendGateway = new StubReaderExtendFieldGateway(fields);

        var response = await new GetReaderDetailQueryHandler(
                gateway, extendGateway, new StubThesisInfoGateway(), NullLogger<GetReaderDetailQueryHandler>.Instance)
            .Handle(Query("10201401498"), CancellationToken.None);

        Assert.Equal(ApiResponseCodes.Success, response.Code);
        Assert.Equal(ApiResponseCodes.SuccessMessage, response.Msg);
        Assert.Same(info, response.Data!.ReaderInfo);
        Assert.Same(fields, response.Data.ReaderInfo.ExtendFields);
        Assert.Null(response.Data.ReaderInfo.LogoffStatus);
        Assert.Equal(ReaderQueryType.Account.ToLspCode(), gateway.LastQuery!.Type);
        Assert.Equal("10201401498", gateway.LastQuery.FieldValue);
        Assert.True(gateway.LastQuery.ContainAttr);
        Assert.Equal(["10201401498"], extendGateway.AttemptedPrimaryIds);
    }

    [Theory]
    [InlineData("")]
    [InlineData("2026-12-30 16:22:18，自动注销(正常)")]
    public async Task Handle_ShouldExtractLogoffStatusFromExtendField199AndRemoveIt(string content)
    {
        var paperField = new ExtendFieldItem { Id = 198, Name = "论文提交状态", Content = "已审核" };
        var other = new ExtendFieldItem { Id = 200, Name = "其它", Content = "keep" };
        var fields = new List<ExtendFieldItem>
        {
            new() { Id = 199, Name = "注销状态", Content = content },
            paperField,
            other
        };
        var response = await CreateHandler(
                new ReaderInfoQueryResult(true, 0, "操作成功", SampleInfo()),
                extendFieldGateway: new StubReaderExtendFieldGateway(fields))
            .Handle(Query(), CancellationToken.None);

        Assert.Equal(ApiResponseCodes.Success, response.Code);
        Assert.Equal(content, response.Data!.ReaderInfo.LogoffStatus);
        // id=198「论文提交状态」回归 extendFields 正常展示，仅剔除 id=199。
        Assert.Equal([paperField, other], response.Data.ReaderInfo.ExtendFields);
    }

    [Fact]
    public async Task Handle_WithOnlyExtendField199_ShouldOmitExtendFields()
    {
        var fields = new List<ExtendFieldItem>
        {
            new() { Id = 199, Name = "注销状态", Content = "2026-12-30 16:22:18，自动注销(正常)" }
        };
        var response = await CreateHandler(
                new ReaderInfoQueryResult(true, 0, "操作成功", SampleInfo()),
                extendFieldGateway: new StubReaderExtendFieldGateway(fields))
            .Handle(Query(), CancellationToken.None);

        Assert.Equal("2026-12-30 16:22:18，自动注销(正常)", response.Data!.ReaderInfo.LogoffStatus);
        Assert.Null(response.Data.ReaderInfo.ExtendFields);
    }

    [Fact]
    public async Task Handle_WhenExtendFieldQueryFails_ShouldOmitExtendFields()
    {
        var extendGateway = new StubReaderExtendFieldGateway(fail: true);
        var response = await CreateHandler(
            new ReaderInfoQueryResult(true, 0, "操作成功", SampleInfo()),
            extendFieldGateway: extendGateway)
            .Handle(Query(), CancellationToken.None);

        Assert.Equal(ApiResponseCodes.Success, response.Code);
        Assert.NotNull(response.Data!.ReaderInfo);
        Assert.Null(response.Data.ReaderInfo.ExtendFields);
        Assert.Equal(["10201401498"], extendGateway.AttemptedPrimaryIds);
    }

    [Fact]
    public async Task Handle_WhenExtendFieldThrows_ShouldOmitExtendFields()
    {
        var extendGateway = new StubReaderExtendFieldGateway(exception: new LibspApiException("扩展字段失败"));
        var response = await CreateHandler(
            new ReaderInfoQueryResult(true, 0, "操作成功", SampleInfo()),
            extendFieldGateway: extendGateway)
            .Handle(Query(), CancellationToken.None);

        Assert.Equal(ApiResponseCodes.Success, response.Code);
        Assert.NotNull(response.Data!.ReaderInfo);
        Assert.Null(response.Data.ReaderInfo.ExtendFields);
    }

    [Fact]
    public async Task Handle_WhenLspBusinessFails_ShouldReturnFailureWithMessage()
    {
        var response = await CreateHandler(new ReaderInfoQueryResult(false, 1001, "读者信息不存在", null))
            .Handle(Query(), CancellationToken.None);

        Assert.Equal(ApiResponseCodes.Failure, response.Code);
        Assert.Equal("LSP 读者信息不存在", response.Msg);
        Assert.Null(response.Data);
    }

    [Fact]
    public async Task Handle_WhenLspReturnsNoData_ShouldReturnFailure()
    {
        var response = await CreateHandler(new ReaderInfoQueryResult(true, 0, "操作成功", null))
            .Handle(Query(), CancellationToken.None);

        Assert.Equal(ApiResponseCodes.Failure, response.Code);
        Assert.Equal("LSP 中未查询到读者信息", response.Msg);
        Assert.Null(response.Data);
    }

    [Fact]
    public async Task Handle_WhenLspThrows_ShouldReturnServiceFailure()
    {
        var response = await CreateHandler(lspException: new LibspApiException("上游异常"))
            .Handle(Query(), CancellationToken.None);

        Assert.Equal(ApiResponseCodes.Failure, response.Code);
        Assert.Equal("LSP 服务连接或处理失败", response.Msg);
        Assert.Null(response.Data);
    }

    [Fact]
    public async Task Handle_WithUseCacheFalse_ShouldPassThroughToBothGateways()
    {
        var gateway = new StubReaderInfoGateway(new ReaderInfoQueryResult(true, 0, "操作成功", SampleInfo()));
        var extendGateway = new StubReaderExtendFieldGateway();

        var thesisGateway = new StubThesisInfoGateway();
        await new GetReaderDetailQueryHandler(
                gateway, extendGateway, thesisGateway, NullLogger<GetReaderDetailQueryHandler>.Instance)
            .Handle(new GetReaderDetailQuery("10201401498", UseCache: false), CancellationToken.None);

        Assert.False(gateway.LastUseCache);
        Assert.False(extendGateway.LastUseCache);
        // 论文状态始终实时查询，不受 useCache 影响。
        Assert.Equal(["10201401498"], thesisGateway.AttemptedPstuNumbers);
    }

    [Fact]
    public void Validator_ShouldRequireOnlyReaderId()
    {
        var validator = new GetReaderDetailQueryValidator();

        Assert.False(validator.Validate(Query(null)).IsValid);
        Assert.False(validator.Validate(Query("123")).IsValid);
        Assert.False(validator.Validate(Query(new string('1', 41))).IsValid);
        Assert.True(validator.Validate(Query("202510130308")).IsValid);
    }

    [Fact]
    public async Task Handle_ShouldExposeBothFetchedAtTimestamps()
    {
        var infoFetchedAt = new DateTimeOffset(2026, 12, 30, 10, 0, 0, TimeSpan.Zero);
        var extendFetchedAt = new DateTimeOffset(2026, 12, 30, 9, 58, 0, TimeSpan.Zero);
        var fields = new List<ExtendFieldItem> { new() { Id = 199, Name = "注销状态", Content = "" } };
        var gateway = new StubReaderInfoGateway(
            new ReaderInfoQueryResult(true, 0, "操作成功", SampleInfo(), infoFetchedAt));
        var extendGateway = new StubReaderExtendFieldGateway(
            fields, fetchedAt: extendFetchedAt);

        var response = await new GetReaderDetailQueryHandler(
                gateway, extendGateway, new StubThesisInfoGateway(), NullLogger<GetReaderDetailQueryHandler>.Instance)
            .Handle(Query(), CancellationToken.None);

        Assert.Equal(ApiResponseCodes.Success, response.Code);
        // 以中国时间 UTC+8 展示，绝对时刻不变。
        Assert.Equal(TimeSpan.FromHours(8), response.Data!.ReaderInfoFetchedAt!.Value.Offset);
        Assert.Equal(infoFetchedAt, response.Data.ReaderInfoFetchedAt.Value.ToUniversalTime());
        Assert.Equal(TimeSpan.FromHours(8), response.Data.ExtendFieldsFetchedAt!.Value.Offset);
        Assert.Equal(extendFetchedAt, response.Data.ExtendFieldsFetchedAt.Value.ToUniversalTime());
    }

    [Fact]
    public async Task Handle_ShouldFillThesisStatusIntoReaderInfo()
    {
        var info = SampleInfo();
        var thesis = new ThesisInfoDto
        {
            PstuNumber = "10201401498",
            Success = true,
            PaperSubmitStatus = ThesisStatus.SubmittedPendingReview,
            PstuZhName = "张三"
        };
        var thesisGateway = new StubThesisInfoGateway(thesis);

        var response = await CreateHandler(
                new ReaderInfoQueryResult(true, 0, "操作成功", info),
                thesisGateway: thesisGateway)
            .Handle(Query("10201401498"), CancellationToken.None);

        Assert.Equal(ApiResponseCodes.Success, response.Code);
        Assert.Same(info, response.Data!.ReaderInfo);
        Assert.Equal(ThesisStatus.SubmittedPendingReview, response.Data.ReaderInfo.PaperSubmitStatus);
        Assert.Equal(["10201401498"], thesisGateway.AttemptedPstuNumbers);
    }

    [Theory]
    [InlineData("99999999999", "张三")]
    [InlineData("10201401498", "李四")]
    public async Task Handle_WhenThesisIdentityMismatch_ShouldNotAssignPaperSubmitStatus(
        string pstuNumber, string pstuZhName)
    {
        var thesis = new ThesisInfoDto
        {
            PstuNumber = pstuNumber,
            Success = true,
            PaperSubmitStatus = ThesisStatus.Approved,
            PstuZhName = pstuZhName
        };
        var response = await CreateHandler(
                new ReaderInfoQueryResult(true, 0, "操作成功", SampleInfo()),
                thesisGateway: new StubThesisInfoGateway(thesis))
            .Handle(Query("10201401498"), CancellationToken.None);

        Assert.Equal(ApiResponseCodes.Success, response.Code);
        Assert.Null(response.Data!.ReaderInfo.PaperSubmitStatus);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Handle_WhenThesisQueryUnavailable_ShouldDegradeWithoutAffectingDetail(bool throwException)
    {
        var thesisGateway = new StubThesisInfoGateway(
            result: null, exception: throwException ? new HttpRequestException("论文系统不可用") : null);
        var response = await CreateHandler(
                new ReaderInfoQueryResult(true, 0, "操作成功", SampleInfo()),
                thesisGateway: thesisGateway)
            .Handle(Query(), CancellationToken.None);

        Assert.Equal(ApiResponseCodes.Success, response.Code);
        Assert.Equal(ApiResponseCodes.SuccessMessage, response.Msg);
        Assert.NotNull(response.Data!.ReaderInfo);
        Assert.Null(response.Data.ReaderInfo.PaperSubmitStatus);
    }

    [Fact]
    public void ReaderInfoDto_ShouldOmitExtendFieldsWhenNull()
    {
        var json = JsonSerializer.Serialize(new ReaderInfoDto(), new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.DoesNotContain("extendFields", json);
    }

    private sealed class StubThesisInfoGateway(
        ThesisInfoDto? result = null,
        Exception? exception = null) : IThesisInfoGateway
    {
        public List<string> AttemptedPstuNumbers { get; } = [];

        public Task<ThesisInfoDto?> QueryAsync(string pstuNumber, CancellationToken cancellationToken = default)
        {
            AttemptedPstuNumbers.Add(pstuNumber);
            if (exception is not null)
            {
                throw exception;
            }

            return Task.FromResult(result);
        }
    }

    private sealed class StubReaderInfoGateway(
        ReaderInfoQueryResult? result = null,
        Exception? exception = null) : IReaderInfoGateway
    {
        public ReaderQuery? LastQuery { get; private set; }
        public bool LastUseCache { get; private set; } = true;

        public Task<ReaderInfoQueryResult> GetBasicInfoAsync(
            ReaderQuery query, CancellationToken cancellationToken = default, bool useCache = true)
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

    private sealed class StubReaderExtendFieldGateway(
        List<ExtendFieldItem>? items = null,
        bool fail = false,
        Exception? exception = null,
        DateTimeOffset? fetchedAt = null) : IReaderExtendFieldGateway
    {
        public List<string> AttemptedPrimaryIds { get; } = [];
        public bool LastUseCache { get; private set; } = true;

        public Task<ReaderExtendFieldQueryResult> QueryAsync(
            string primaryId, CancellationToken cancellationToken = default, bool useCache = true)
        {
            AttemptedPrimaryIds.Add(primaryId);
            LastUseCache = useCache;
            if (exception is not null)
            {
                throw exception;
            }

            return Task.FromResult(fail
                ? new ReaderExtendFieldQueryResult(false, 1, "查询失败", null)
                : new ReaderExtendFieldQueryResult(true, 0, "操作成功",
                    new ReaderExtendFieldData { Items = items ?? [], TotalCount = items?.Count ?? 0, UserId = 1 },
                    fetchedAt));
        }

        public Task<ReaderExtendFieldUpdateResult> UpdateAsync(
            int userId, IReadOnlyList<ExtendFieldUpdateItem> items, CancellationToken cancellationToken = default)
            => Task.FromResult(new ReaderExtendFieldUpdateResult(true, 0, "操作成功"));
    }
}
