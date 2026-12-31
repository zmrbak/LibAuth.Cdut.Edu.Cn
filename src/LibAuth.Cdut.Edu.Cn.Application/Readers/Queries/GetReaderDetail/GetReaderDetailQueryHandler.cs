using MediatR;
using Microsoft.Extensions.Logging;
using LibAuth.Cdut.Edu.Cn.Application.Common;
using LibAuth.Cdut.Edu.Cn.Domain.Graduation;
using LibAuth.Cdut.Edu.Cn.Domain.Readers;

namespace LibAuth.Cdut.Edu.Cn.Application.Readers.Queries.GetReaderDetail;

/// <summary>
/// 只读查询 LSP 详细读者信息：按读者账号固定查询基础信息（<c>containAttr=true</c>）与
/// 读者扩展字段列表（文档 6.4），并实时查询论文系统提交状态，合并为 <see cref="ReaderDetailDto"/>，不执行任何写操作。
/// 两块 LSP 数据分别携带实际从 LSP 拉取的时间（以中国时间 UTC+8 展示）；论文查询不缓存，失败时降级为空不影响详情展示。
/// </summary>
public sealed class GetReaderDetailQueryHandler(
    IReaderInfoGateway readerInfoGateway,
    IReaderExtendFieldGateway extendFieldGateway,
    IThesisInfoGateway thesisInfoGateway,
    ILogger<GetReaderDetailQueryHandler> logger)
    : IRequestHandler<GetReaderDetailQuery, ApiResponse<ReaderDetailDto>>
{
    // 中国标准时间（UTC+8，无夏令时）；仅调整显示偏移，绝对时刻不变。
    private static readonly TimeSpan ChinaOffset = TimeSpan.FromHours(8);

    public async Task<ApiResponse<ReaderDetailDto>> Handle(
        GetReaderDetailQuery request,
        CancellationToken cancellationToken)
    {
        var query = ReaderQuery.Create(ReaderQueryType.Account, request.ReaderId, null, containAttr: true);
        ReaderInfoDto info;
        DateTimeOffset? infoFetchedAt;
        try
        {
            var result = await readerInfoGateway.GetBasicInfoAsync(query, cancellationToken, request.UseCache);
            if (!result.Success)
            {
                return new ApiResponse<ReaderDetailDto>(
                    ApiResponseCodes.Failure,
                    LspFailureMessage.Format(result.Message, "读者信息查询失败"),
                    null);
            }

            if (result.Data is null)
            {
                return new ApiResponse<ReaderDetailDto>(
                    ApiResponseCodes.Failure,
                    "LSP 中未查询到读者信息",
                    null);
            }

            info = result.Data;
            infoFetchedAt = result.FetchedAt;
        }
        catch (LibspApiException)
        {
            return new ApiResponse<ReaderDetailDto>(ApiResponseCodes.Failure, "LSP 服务连接或处理失败", null);
        }

        var (extendFields, extendFetchedAt) = await QueryExtendFieldsAsync(
            info.AccountId, request.UseCache, cancellationToken);
        info.LogoffStatus = ExtendFieldParser.ExtractLogoffStatus(extendFields, out var remainingFields);
        info.ExtendFields = remainingFields.Count > 0 ? remainingFields : null;
        await FillThesisStatusAsync(info, info.AccountId ?? request.ReaderId, cancellationToken);

        return new ApiResponse<ReaderDetailDto>(
            ApiResponseCodes.Success,
            ApiResponseCodes.SuccessMessage,
            new ReaderDetailDto(info, ToChinaTime(infoFetchedAt), ToChinaTime(extendFetchedAt)));
    }

    private static DateTimeOffset? ToChinaTime(DateTimeOffset? value)
        => value?.ToOffset(ChinaOffset);

    /// <summary>
    /// 实时查询论文系统提交状态并写入读者基础信息；仅当论文系统返回的学工号/姓名与读者匹配时才赋值，
    /// 查询失败或身份不匹配时留空，不影响详情展示。
    /// </summary>
    private async Task FillThesisStatusAsync(
        ReaderInfoDto info,
        string? pstuNumber,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(pstuNumber))
        {
            return;
        }

        try
        {
            var thesis = await thesisInfoGateway.QueryAsync(pstuNumber, cancellationToken);
            if (thesis is null)
            {
                logger.LogWarning("论文提交状态查询未返回数据：pstuNumber={PstuNumber}", pstuNumber);
                return;
            }

            var submission = new ThesisSubmission(
                thesis.PaperSubmitStatus, thesis.PstuNumber, thesis.PstuZhName);
            if (submission.IsIdentityMatch(info.AccountId?.Trim() ?? pstuNumber.Trim(), info.Name?.Trim() ?? string.Empty))
            {
                info.PaperSubmitStatus = thesis.PaperSubmitStatus;
            }
            else
            {
                logger.LogWarning(
                    "论文系统身份与读者不匹配，不展示论文状态：pstuNumber={PstuNumber}, thesisNumber={ThesisNumber}, name={Name}, thesisName={ThesisName}",
                    pstuNumber, thesis.PstuNumber, info.Name, thesis.PstuZhName);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "论文提交状态查询异常：pstuNumber={PstuNumber}", pstuNumber);
        }
    }

    /// <summary>
    /// 按读者账号（accountId）查询扩展字段列表（文档 6.4），同时返回结果及实际拉取时刻。
    /// <para>查询失败或无数据时记录日志并降级为空列表（fetchedAt 为 null），不影响基础详情展示。</para>
    /// </summary>
    private async Task<(IReadOnlyList<ExtendFieldItem> Items, DateTimeOffset? FetchedAt)> QueryExtendFieldsAsync(
        string? primaryId,
        bool useCache,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(primaryId))
        {
            return ([], null);
        }

        try
        {
            var result = await extendFieldGateway.QueryAsync(primaryId.Trim(), cancellationToken, useCache);
            var items = result.Success ? result.Data?.Items : null;
            if (items is { Count: > 0 })
            {
                logger.LogInformation(
                    "读者扩展字段查询命中：primaryId={PrimaryId}, count={Count}",
                    primaryId, items.Count);
                return (items, result.FetchedAt);
            }

            logger.LogWarning(
                "读者扩展字段查询未返回数据：primaryId={PrimaryId}, success={Success}, errCode={ErrCode}, message={Message}, count={Count}",
                primaryId, result.Success, result.ErrorCode, result.Message, items?.Count ?? 0);
            return ([], null);
        }
        catch (LibspApiException ex)
        {
            logger.LogWarning(ex, "读者扩展字段查询异常：primaryId={PrimaryId}", primaryId);
            return ([], null);
        }
    }
}
