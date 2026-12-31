using MediatR;

namespace LibAuth.Cdut.Edu.Cn.Application.XiJia.Queries.GetXiJiaCardByPhysicalCard;

/// <summary>按物理卡号查询一卡通信息（返回一卡通原始 JSON 文本）。</summary>
/// <param name="CardMac">物理卡号。</param>
/// <param name="IsHex">是否按十六进制转换。</param>
public sealed record GetXiJiaCardByPhysicalCardQuery(string CardMac, bool IsHex = false) : IRequest<string>;
