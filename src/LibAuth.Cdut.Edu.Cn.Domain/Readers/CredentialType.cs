using System.Globalization;

namespace LibAuth.Cdut.Edu.Cn.Domain.Readers;

/// <summary>
/// LSP 读者证件类型（<c>/open/userLoanDetail</c> 的 <c>userIdType</c> 参数，文档 4.1）。
/// <para>枚举数值对应两位编码（01-05），通过 <see cref="ToLspCode"/> 转换为请求字符串。</para>
/// </summary>
public enum CredentialType
{
    /// <summary>01 读者账号。</summary>
    ReaderAccount = 1,

    /// <summary>02 读者条码号。</summary>
    ReaderBarcode = 2,

    /// <summary>03 身份证号。</summary>
    IdCard = 3,

    /// <summary>04 市民卡号。</summary>
    CitizenCard = 4,

    /// <summary>05 社保卡号。</summary>
    SocialSecurityCard = 5,
}

/// <summary><see cref="CredentialType"/> 到 LSP 请求编码的转换。</summary>
public static class CredentialTypeExtensions
{
    /// <summary>转换为 LSP <c>userIdType</c> 两位字符串（如 <see cref="CredentialType.ReaderAccount"/> → "01"）。</summary>
    public static string ToLspCode(this CredentialType type)
        => ((int)type).ToString("D2", CultureInfo.InvariantCulture);
}
