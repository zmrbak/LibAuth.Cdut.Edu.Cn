using MediatR;
using Microsoft.AspNetCore.Mvc;
using LibAuth.Cdut.Edu.Cn.Api.Filters;
using LibAuth.Cdut.Edu.Cn.Application.XiJia.Queries.GetXiJiaCardByNumber;
using LibAuth.Cdut.Edu.Cn.Application.XiJia.Queries.GetXiJiaCardByPhysicalCard;
using LibAuth.Cdut.Edu.Cn.Application.XiJia.Queries.GetXiJiaCardByUserName;

namespace LibAuth.Cdut.Edu.Cn.Api.Controllers;

/// <summary>一卡通查询 HTTP 适配层（通过 [IpWhitelist] 限制来源 IP；只发送 MediatR Query 并透传原始 JSON 文本）。</summary>
[IpWhitelist]
[ApiController]
[Route("/Xijia/Card")]
public class XiJiaController(ISender sender) : ControllerBase
{
    [HttpGet("CardNumber/{cardNumber}")]
    public async Task<IActionResult> GetUserInfoByCardId(
        [FromRoute] string cardNumber, CancellationToken cancellationToken = default)
    {
        var payload = await sender.Send(new GetXiJiaCardByNumberQuery(cardNumber), cancellationToken);
        return Ok(payload);
    }

    [HttpGet("UserName/{userName}")]
    public async Task<IActionResult> GetUserInfoByUserName(
        string userName, CancellationToken cancellationToken = default)
    {
        var payload = await sender.Send(new GetXiJiaCardByUserNameQuery(userName), cancellationToken);
        return Ok(payload);
    }

    [HttpGet("CardMac/{cardMac}/{IsHex?}")]
    public async Task<IActionResult> GetUserInfoByCardMacHex(
        string cardMac, bool IsHex = false, CancellationToken cancellationToken = default)
    {
        var payload = await sender.Send(new GetXiJiaCardByPhysicalCardQuery(cardMac, IsHex), cancellationToken);
        return Ok(payload);
    }
}
