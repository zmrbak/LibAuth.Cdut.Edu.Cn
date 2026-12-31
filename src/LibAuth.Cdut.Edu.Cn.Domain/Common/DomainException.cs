namespace LibAuth.Cdut.Edu.Cn.Domain.Common;

/// <summary>
/// 领域规则异常。
/// <para>
/// 当业务概念本身的约束被违反时抛出，例如卡号为空、查询类型不在 1-5 范围内。
/// Api 层会把该异常统一映射为 HTTP 400。
/// </para>
/// </summary>
public sealed class DomainException(string message) : Exception(message);
