using MediatR;

namespace LibAuth.Cdut.Edu.Cn.Application.XiJia.Queries.GetXiJiaCardByNumber;

/// <summary>按学工号查询一卡通信息（返回格式化后的一卡通原始 JSON 文本）。</summary>
public sealed record GetXiJiaCardByNumberQuery(string CardNumber) : IRequest<string>;
