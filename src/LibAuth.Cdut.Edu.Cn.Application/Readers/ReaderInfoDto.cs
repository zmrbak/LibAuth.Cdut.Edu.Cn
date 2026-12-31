using System.Text.Json.Serialization;

namespace LibAuth.Cdut.Edu.Cn.Application.Readers;

/// <summary>
/// LSP 开放平台返回的读者基础信息模型。
/// <para>
/// 字段与 LSP 接口 JSON 属性对应（默认 Web 命名策略为 camelCase，
/// 因此 C# 的 <c>UserId</c> 自动匹配 JSON 的 <c>userId</c>）。
/// 云图接口只使用其中一部分字段，完整模型保留用于扩展属性/地址等未来需求。
/// </para>
/// </summary>
public sealed class ReaderInfoDto
{
    /// <summary>图书馆代码（来自 /open/fu/userinfo/basicinfo/ 响应，供 /open/logoff2 使用）。</summary>
    public string? LibCode { get; set; }

    /// <summary>LSP 内部用户 ID。</summary>
    public long? UserId { get; set; }

    /// <summary>读者账号（云图响应的 readerID 仅取此字段）。</summary>
    public string? AccountId { get; set; }

    /// <summary>姓名。</summary>
    public string? Name { get; set; }

    /// <summary>证件号（如身份证号）。</summary>
    public string? CardId { get; set; }

    /// <summary>读者条码号/证号（云图卡号的优先来源）。</summary>
    public string? UserBarcode { get; set; }

    /// <summary>读者状态码（云图状态映射只使用此字段）。</summary>
    public string? PatronStatus { get; set; }

    /// <summary>押金。</summary>
    public decimal? Deposit { get; set; }

    /// <summary>预付款。</summary>
    public decimal? Prepayment { get; set; }

    /// <summary>服务费。</summary>
    public decimal? ServiceCharge { get; set; }

    /// <summary>头像地址。</summary>
    public string? PicUrl { get; set; }

    /// <summary>性别（LSP 约定 0 男、1 女）。</summary>
    public string? Gender { get; set; }

    /// <summary>电子邮箱。</summary>
    public string? Email { get; set; }

    /// <summary>手机号。</summary>
    public string? Phone { get; set; }

    /// <summary>出生日期。</summary>
    public string? BirthDate { get; set; }

    /// <summary>LSP 原始状态字段（云图状态不再使用此字段）。</summary>
    public string? Status { get; set; }

    /// <summary>注册日期。</summary>
    public string? RegDate { get; set; }

    /// <summary>证件有效期（云图状态不再根据它改写）。</summary>
    public string? ExpirationDate { get; set; }

    /// <summary>读者类别 ID。</summary>
    public long? UserGroupId { get; set; }

    /// <summary>读者类别代码。</summary>
    public string? UserGroupCode { get; set; }

    /// <summary>读者类别名称（云图 userClass 来源）。</summary>
    public string? UserGroupName { get; set; }

    /// <summary>借阅规则描述。</summary>
    public string? Rule { get; set; }

    /// <summary>可借数量。</summary>
    public int? BookNum { get; set; }

    /// <summary>借阅期限（天）。</summary>
    public int? LimitDays { get; set; }

    /// <summary>扩展属性（院系、部门、班级等，云图 department 来源）。</summary>
    public ReaderAttributesDto? UserAttrs { get; set; }

    /// <summary>读者地址列表。</summary>
    public List<ReaderAddressDto>? UserAddresses { get; set; }

    /// <summary>论文提交状态（来自论文系统实时查询，身份不匹配或失败时为 null）。</summary>
    public string? PaperSubmitStatus { get; set; }

    /// <summary>离校注销状态（取「注销状态」扩展字段 id=199 的 content，即「时间，自动注销(…)」，已从扩展字段列表解析移除）。</summary>
    public string? LogoffStatus { get; set; }

    /// <summary>读者扩展字段列表（文档 6.4 的 <c>id</c>/<c>name</c>/<c>content</c>，已剔除离校注销标记项；无数据时省略）。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<ExtendFieldItem>? ExtendFields { get; set; }
}
