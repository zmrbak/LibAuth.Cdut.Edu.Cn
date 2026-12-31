using LibAuth.Cdut.Edu.Cn.Application.Readers;
using LibAuth.Cdut.Edu.Cn.Domain.Graduation;

namespace LibAuth.Cdut.Edu.Cn.Application.Graduation;

/// <summary>
/// 将 LSP 读者基础信息与欠费/未还书信息映射为离校审核所需的读者数据。
/// <para>
/// 基础信息来自 <c>/open/fu/userinfo/basicinfo/</c>，欠书数与欠款金额来自
/// <c>/open/userLoanDetail</c>；论文提交备注（研究生审核用）待接入扩展字段后补充。
/// </para>
/// </summary>
public static class GraduationReaderMapper
{
    public static GraduationReader Map(ReaderInfoDto dto, string requestedStudentNumber) => new(
        StuNumber: string.IsNullOrWhiteSpace(dto.AccountId) ? requestedStudentNumber : dto.AccountId.Trim(),
        StuName: dto.Name?.Trim() ?? string.Empty,
        StuClass: dto.UserGroupName?.Trim() ?? string.Empty,
        BookMoney: 0,
        BookCount: 0,
        Remark: string.Empty,
        LostOrCancelled: dto.PatronStatus?.Trim(),
        LibCode: dto.LibCode?.Trim());

    /// <summary>将欠费/未还书查询结果合并入离校读者数据。</summary>
    public static GraduationReader ApplyLoanDetail(GraduationReader reader, UserLoanDetailDto loanDetail) => reader with
    {
        BookCount = loanDetail.ReturnBookTotal ?? 0,
        // 欠款金额按向上取整的元数参与审核，保证任意正数欠款都会触发不通过。
        BookMoney = loanDetail.AmountTotal is > 0 ? (int)Math.Ceiling(loanDetail.AmountTotal.Value) : 0
    };

    /// <summary>存在未还书或欠款时返回不通过原因；均无则返回 null。</summary>
    public static string? BuildDebtReason(UserLoanDetailDto loan)
    {
        var books = loan.ReturnBookTotal is > 0 ? $"有{loan.ReturnBookTotal}本书未归还。" : string.Empty;
        var fine = loan.AmountTotal is > 0 ? $"欠赔款{(int)Math.Ceiling(loan.AmountTotal.Value)}元。" : string.Empty;
        return books.Length + fine.Length == 0 ? null : books + fine;
    }
}
