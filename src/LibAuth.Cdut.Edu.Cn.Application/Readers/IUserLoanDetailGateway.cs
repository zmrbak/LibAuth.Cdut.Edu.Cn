using LibAuth.Cdut.Edu.Cn.Domain.Readers;

namespace LibAuth.Cdut.Edu.Cn.Application.Readers;

/// <summary>
/// 查询读者欠费与未还书信息的网关端口（对应 LSP <c>POST /open/userLoanDetail</c>）。
/// </summary>
public interface IUserLoanDetailGateway
{
    /// <summary>
    /// 按证件类型与证件号查询读者的欠费与未还书信息。
    /// </summary>
    /// <param name="userIdType">证件类型（01 读者账号；02 读者条码号；03 身份证号；04 市民卡号；05 社保卡号）。</param>
    /// <param name="primaryId">与 <paramref name="userIdType"/> 对应的证件号。</param>
    Task<UserLoanDetailQueryResult> GetAsync(
        CredentialType userIdType,
        string primaryId,
        CancellationToken cancellationToken = default);
}

/// <summary>LSP <c>/open/userLoanDetail</c> 的业务结果。</summary>
public sealed record UserLoanDetailQueryResult(
    bool Success,
    int ErrorCode,
    string? Message,
    UserLoanDetailDto? Data);

/// <summary>读者欠费与未还书信息（对应文档 4.1 出参 data）。</summary>
public sealed class UserLoanDetailDto
{
    public string? PrimaryId { get; set; }
    public string? UserName { get; set; }
    public int? ReturnBookTotal { get; set; }
    public List<string>? ReturnNames { get; set; }
    public string? ReturnBookStatus { get; set; }
    public decimal? AmountTotal { get; set; }
    public string? ArrearStatus { get; set; }
    public string? PeccancyStatus { get; set; }
    public string? PatronStatus { get; set; }
    public string? CanLogOut { get; set; }
    public string? CannotLogOutReason { get; set; }
}
