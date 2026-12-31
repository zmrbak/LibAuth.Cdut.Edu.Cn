using MediatR;
using LibAuth.Cdut.Edu.Cn.Application.Common;
using LibAuth.Cdut.Edu.Cn.Application.Readers;
using LibAuth.Cdut.Edu.Cn.Application.YunTu;
using LibAuth.Cdut.Edu.Cn.Domain.Graduation;
using LibAuth.Cdut.Edu.Cn.Domain.Readers;

namespace LibAuth.Cdut.Edu.Cn.Application.Graduation;

/// <summary>
/// 毕业离校审核处理器，按「读取读者 → 论文查询 → 领域判定 → 离校更新 → 持久化」五阶段编排。
/// <para>
/// 参数校验由 <see cref="CheckGraduationQueryValidator"/> 经 MediatR 管道自动执行；
/// 读者基础信息与欠费明细来自 LSP 网关，审核通过后写扩展字段并调用 <c>/open/logoff2</c> 注销读者证；
/// 停用与审核日志经由 <see cref="IGraduationReaderRepository"/> 端口，当前为空实现，不访问数据库。
/// 响应采用项目标准 <see cref="ApiResponse{T}"/>（code/msg/data）。
/// </para>
/// </summary>
public sealed class CheckGraduationQueryHandler(
    IReaderInfoGateway readerInfoGateway,
    IUserLoanDetailGateway userLoanDetailGateway,
    IReaderLogoffGateway readerLogoffGateway,
    IThesisSubmissionGateway thesisSubmissionGateway,
    IReaderExtendFieldGateway extendFieldGateway,
    IGraduationReaderRepository repository,
    IReaderCacheInvalidator cacheInvalidator) : IRequestHandler<CheckGraduationQuery, ApiResponse<GraduationCheckDto>>
{
    public async Task<ApiResponse<GraduationCheckDto>> Handle(
        CheckGraduationQuery request,
        CancellationToken cancellationToken)
    {
        var readerId = request.ReaderId!;
        var name = request.Name!;
        var mode = GraduationMode.FromType(request.Mode);
        var useCache = request.UseCache;

        var loaded = await LoadReaderAsync(readerId, name, useCache, cancellationToken);
        var response = await HandleCoreAsync(loaded, readerId, name, mode, useCache, cancellationToken);
        if (response.Data is null)
        {
            return response;
        }

        // 在写扩展字段/注销之后读取扩展字段供响应展示；解析「注销状态」(id=199) 为 logoffStatus 并剔除该条，无剩余则省略 extendFields。
        // 所有查到读者的响应都展示 logoffStatus（各类型读者离校通过时均会写入注销状态）。
        // 放在写操作之后，确保展示的是本次写入的「当前时间，自动注销(…)」，而非写入前的旧值。
        var showExtendFields = loaded.Reader is not null;
        var (logoffStatus, remainingFields) = showExtendFields
            ? ExtractDisplayFields(await QueryExtendFieldsAsync(readerId, useCache, cancellationToken))
            : (null, (IReadOnlyList<ExtendFieldItem>?)null);

        return response with
        {
            Data = response.Data with
            {
                LogoffStatus = logoffStatus,
                ExtendFields = remainingFields
            }
        };
    }

    private static (string? LogoffStatus, IReadOnlyList<ExtendFieldItem>? ExtendFields) ExtractDisplayFields(
        IReadOnlyList<ExtendFieldItem> items)
    {
        var logoffStatus = ExtendFieldParser.ExtractLogoffStatus(items, out var remainingFields);
        return (logoffStatus, remainingFields.Count > 0 ? remainingFields : null);
    }

    /// <summary>查询读者扩展字段列表；失败时降级为空列表。</summary>
    private async Task<IReadOnlyList<ExtendFieldItem>> QueryExtendFieldsAsync(
        string? primaryId,
        bool useCache,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(primaryId))
        {
            return [];
        }

        try
        {
            var result = await extendFieldGateway.QueryAsync(primaryId.Trim(), cancellationToken, useCache);
            return result.Success && result.Data?.Items is not null ? result.Data.Items : [];
        }
        catch (LibspApiException)
        {
            return [];
        }
    }

    private async Task<ApiResponse<GraduationCheckDto>> HandleCoreAsync(
        ReaderLoadResult loaded,
        string readerId,
        string name,
        GraduationMode mode,
        bool useCache,
        CancellationToken cancellationToken)
    {
        if (loaded.EarlyResponse is not null)
        {
            return loaded.EarlyResponse;
        }

        // 仅「博硕士研究生」按 readerId 查论文系统，四阶段短路；失败即报错返回。
        var thesisFailure = await CheckThesisAsync(loaded.Reader, readerId, mode, cancellationToken);
        if (thesisFailure is not null)
        {
            return thesisFailure;
        }

        var decision = GraduationCheckRules.Evaluate(loaded.Reader, name);

        if (decision.IsApproved && loaded.Reader is { } reader)
        {
            var failure = await TryCompleteGraduationAsync(reader, readerId, mode, useCache, cancellationToken);
            if (failure is not null)
            {
                return failure;
            }

            decision = decision with { Reason = "已办自助离校" };
        }

        if (!await TryApplyPersistenceAsync(loaded.Reader, name, mode, decision, cancellationToken))
        {
            return GraduationResponseFactory.ServiceFailure();
        }

        return GraduationResponseFactory.FromDecision(decision, readerId);
    }

    /// <summary>
    /// 读取读者基础信息并做前置校验：按学工号未查到、提供姓名与读者姓名不一致时立即报错返回；
    /// 随后补充欠费/未还书明细，已注销读者、上游失败或存在欠款时以 <see cref="ReaderLoadResult.EarlyResponse"/> 提前结束。
    /// </summary>
    private async Task<ReaderLoadResult> LoadReaderAsync(
        string readerId,
        string name,
        bool useCache,
        CancellationToken cancellationToken)
    {
        GraduationReader reader;
        UserLoanDetailDto loan;
        try
        {
            var query = ReaderQuery.Create(ReaderQueryType.Account, readerId, null, false);
            var basic = await readerInfoGateway.GetBasicInfoAsync(query, cancellationToken, useCache);
            if (!basic.Success || basic.Data is null)
            {
                return ReaderLoadResult.Stop(GraduationResponseFactory.Fail(
                    GraduationCheckRules.ReaderNotFoundReason,
                    new GraduationCheckDto(ReaderId: readerId, Approved: false)));
            }

            reader = GraduationReaderMapper.Map(basic.Data, readerId);
            if (!string.Equals(reader.StuName, name, StringComparison.Ordinal))
            {
                return ReaderLoadResult.Stop(GraduationResponseFactory.Fail(
                    GraduationCheckRules.NameMismatchReason, FailureDetail(reader, readerId)));
            }

            if (reader.IsCancelled)
            {
                return ReaderLoadResult.Stop(GraduationResponseFactory.Succeed(
                    GraduationResponseFactory.Detail(reader.StuName, readerId, reader.StuClass, approved: true)), reader);
            }

            // 欠费/未还书为离校审核必验数据，查询失败不能按 0 误放行。
            var loanResult = await userLoanDetailGateway.GetAsync(
                CredentialType.ReaderAccount, readerId, cancellationToken);
            if (!loanResult.Success || loanResult.Data is null)
            {
                return ReaderLoadResult.Stop(GraduationResponseFactory.ServiceFailure(), reader);
            }

            loan = loanResult.Data;
        }
        catch (LibspApiException)
        {
            return ReaderLoadResult.Stop(GraduationResponseFactory.ServiceFailure());
        }

        var debtReason = GraduationReaderMapper.BuildDebtReason(loan);
        if (debtReason is not null)
        {
            return ReaderLoadResult.Stop(GraduationResponseFactory.Fail(
                debtReason, FailureDetail(reader, readerId)), reader);
        }

        return ReaderLoadResult.Continue(GraduationReaderMapper.ApplyLoanDetail(reader, loan));
    }

    /// <summary>
    /// 仅「博硕士研究生」按 <paramref name="readerId"/> 查论文系统并做四阶段短路判定：
    /// 查不到人 / 姓名不匹配 / 非「已审核」均报错返回，正常返回 null。
    /// </summary>
    private async Task<ApiResponse<GraduationCheckDto>?> CheckThesisAsync(
        GraduationReader? reader,
        string readerId,
        GraduationMode mode,
        CancellationToken cancellationToken)
    {
        if (reader is null || !mode.RequiresThesisCheck || !reader.RequiresThesisCheck)
        {
            return null;
        }

        ThesisSubmission? thesis;
        try
        {
            thesis = await thesisSubmissionGateway.GetSubmissionAsync(readerId, cancellationToken);
        }
        catch (LibspApiException)
        {
            thesis = null;
        }

        var failure = ThesisCheckRules.FirstFailure(thesis, reader.StuName, readerId);
        return failure is null
            ? null
            : GraduationResponseFactory.Fail(failure, FailureDetail(reader, readerId));
    }

    /// <summary>审核通过后依次写扩展字段与注销读者证；成功返回 null，失败返回带读者信息的失败响应。</summary>
    private async Task<ApiResponse<GraduationCheckDto>?> TryCompleteGraduationAsync(
        GraduationReader reader,
        string readerId,
        GraduationMode mode,
        bool useCache,
        CancellationToken cancellationToken)
    {
        var extendFailure = await TryUpdateExtendFieldsAsync(reader, reader.StuNumber, mode, useCache, cancellationToken);
        if (extendFailure is not null)
        {
            return GraduationResponseFactory.Fail(extendFailure, FailureDetail(reader, readerId));
        }

        var logoffFailure = await TryLogoffAsync(reader.StuNumber, reader.LibCode, cancellationToken);
        return logoffFailure is not null
            ? GraduationResponseFactory.Fail(logoffFailure, FailureDetail(reader, readerId))
            : null;
    }

    /// <summary>调用 LSP 注销读者证并解释返回码；成功返回 null，失败返回原因。</summary>
    private async Task<string?> TryLogoffAsync(
        string primaryId,
        string? libCode,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await readerLogoffGateway.LogoffAsync(
                ReaderLogoffRules.RedrflagExecute,
                primaryId,
                libCode,
                cancellationToken);

            if (!result.Success || result.Data is null)
            {
                return LspFailureMessage.Format(result.Message, "读者证注销失败");
            }

            var (ok, reason) = ReaderLogoffRules.Interpret(result.Data.Retflag, result.Data.Message);
            if (ok)
            {
                // 注销成功后立即失效该读者相关的全部 LSP 缓存，避免读到注销前的旧状态。
                cacheInvalidator.Invalidate(primaryId);
                return null;
            }

            return LspFailureMessage.Format(reason, "读者证注销失败");
        }
        catch (LibspApiException)
        {
            return "LSP 读者证注销失败";
        }
    }

    /// <summary>
    /// 查询并写入读者扩展字段「注销状态」(id=199)：
    /// 博硕士研究生按离校模式写「当前时间，自动注销(正常)」或「当前时间，自动注销(非正常离校)」，
    /// 其它读者类型写「当前时间，自动注销」；成功返回 null，失败返回原因。
    /// </summary>
    private async Task<string?> TryUpdateExtendFieldsAsync(
        GraduationReader reader,
        string primaryId,
        GraduationMode mode,
        bool useCache,
        CancellationToken cancellationToken)
    {
        try
        {
            var queryResult = await extendFieldGateway.QueryAsync(primaryId, cancellationToken, useCache);
            if (!queryResult.Success || queryResult.Data is null)
            {
                return LspFailureMessage.Format(queryResult.Message, "读者扩展字段查询失败");
            }

            var userId = queryResult.Data.UserId;
            // 正常离校的「博硕士研究生」已由 CheckThesisAsync 保证论文「已审核」；非正常离校按 mode 免检论文。
            var suffix = reader.RequiresThesisCheck ? mode.AutoLogoffSuffix : "自动注销";
            IReadOnlyList<ExtendFieldUpdateItem> items = [new ExtendFieldUpdateItem(
                ExtendFieldParser.LogoffStatusExtendFieldId,
                $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss}，{suffix}")];

            var updateResult = await extendFieldGateway.UpdateAsync(userId, items, cancellationToken);
            if (!updateResult.Success)
            {
                return LspFailureMessage.Format(updateResult.Message, "读者扩展字段写入失败");
            }

            // 写入成功后立即失效该用户缓存，使本次展示查询与后续 /Reader 都能读到刚写入的内容。
            cacheInvalidator.Invalidate(primaryId);
            return null;
        }
        catch (LibspApiException)
        {
            return "LSP 读者扩展字段操作失败";
        }
    }

    /// <summary>应用停用与审核日志持久化；成功返回 true，异常时返回 false。</summary>
    private async Task<bool> TryApplyPersistenceAsync(
        GraduationReader? reader,
        string name,
        GraduationMode mode,
        GraduationCheckResult decision,
        CancellationToken cancellationToken)
    {
        if (reader is null)
        {
            return true;
        }

        try
        {
            if (decision.IsApproved)
            {
                await repository.DeactivateAsync(reader, mode, cancellationToken);
            }

            await repository.WriteAuditLogAsync(reader, name, mode, decision.IsApproved, cancellationToken);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>构造带读者基本信息的失败明细，避免已有读者数据时输出空字段。</summary>
    private static GraduationCheckDto FailureDetail(GraduationReader reader, string readerId)
        => GraduationResponseFactory.Detail(reader.StuName, readerId, reader.StuClass, approved: false);

    /// <summary>读取阶段结果：<c>Reader</c> 为读者（未检索到时为 null）；非 null 的 <c>EarlyResponse</c> 表示应提前返回。</summary>
    private sealed record ReaderLoadResult(GraduationReader? Reader, ApiResponse<GraduationCheckDto>? EarlyResponse)
    {
        public static ReaderLoadResult Continue(GraduationReader? reader) => new(reader, null);
        public static ReaderLoadResult Stop(ApiResponse<GraduationCheckDto> response, GraduationReader? reader = null)
            => new(reader, response);
    }
}
