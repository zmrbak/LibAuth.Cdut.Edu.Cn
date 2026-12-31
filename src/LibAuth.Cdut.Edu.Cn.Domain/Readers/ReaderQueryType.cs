using System.Globalization;

namespace LibAuth.Cdut.Edu.Cn.Domain.Readers;

/// <summary>
/// LSP 读者基础信息查询类型（<c>/open/fu/userinfo/basicinfo/</c> 的 <c>type</c> 参数，文档 3.1）。
/// <para>枚举数值即 LSP 编码（1-5），通过 <see cref="ToLspCode"/> 转换为请求字符串。</para>
/// </summary>
public enum ReaderQueryType
{
    /// <summary>1 读者证号（条码号）。</summary>
    CardNumber = 1,

    /// <summary>2 读者账号。</summary>
    Account = 2,

    /// <summary>3 读者编号。</summary>
    ReaderNumber = 3,

    /// <summary>4 身份证号。</summary>
    IdCard = 4,

    /// <summary>5 动态二维码。</summary>
    DynamicQrCode = 5,
}

/// <summary><see cref="ReaderQueryType"/> 到 LSP 请求编码的转换。</summary>
public static class ReaderQueryTypeExtensions
{
    /// <summary>转换为 LSP <c>type</c> 字符串（如 <see cref="ReaderQueryType.Account"/> → "2"）。</summary>
    public static string ToLspCode(this ReaderQueryType type)
        => ((int)type).ToString(CultureInfo.InvariantCulture);
}
