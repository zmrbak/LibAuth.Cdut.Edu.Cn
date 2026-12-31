using MediatR;

namespace LibAuth.Cdut.Edu.Cn.Application.XiJia.Queries.GetXiJiaCardByUserName;

/// <summary>按姓名查询一卡通信息（返回一卡通原始 JSON 文本）。</summary>
public sealed record GetXiJiaCardByUserNameQuery(string UserName) : IRequest<string>;
