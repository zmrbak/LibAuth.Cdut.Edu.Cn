using Microsoft.AspNetCore.Mvc;
using LibAuth.Cdut.Edu.Cn.Application.CdutCas;

namespace LibAuth.Cdut.Edu.Cn.Api.Controllers;

/// <summary>
/// CAS 单点登录 HTTP 适配层。
/// </summary>
[Route("api/[controller]")]
[ApiController]
public class CdutCasController(CasAuthApplicationService service) : ControllerBase
{
    [HttpGet]
    [Route("/connect/oauth2/cdutcas/{serviceUrl}/")]
    public IActionResult OAuth1([FromRoute] string serviceUrl)
    {
        var location = service.BeginLogin(serviceUrl);
        return location is null ? BadRequest() : Redirect(location);
    }

    [HttpGet]
    [Route("/connect/cdutcas/redirect/{guid}/")]
    public IActionResult RedirectUrl([FromRoute] string guid, string ticket)
    {
        var location = service.BuildCallbackRedirect(guid, ticket);
        return location is null ? BadRequest() : Redirect(location);
    }

    [HttpGet]
    [Route("/connect/cdutcas/logout")]
    public IActionResult Logout([FromQuery] string returnUrl)
    {
        var location = service.BeginLogout(returnUrl);
        return location is null ? BadRequest() : Redirect(location);
    }

    [HttpGet]
    [Route("/connect/cdutcas/logout/callback")]
    public IActionResult LogoutCallback([FromQuery] string returnUrl)
    {
        var location = service.BuildLogoutCallback(returnUrl);
        return location is null ? BadRequest() : Redirect(location);
    }

    [HttpGet]
    [Route("/connect/cdutcas/{guid}/{ticket}/")]
    public async Task<IActionResult> GetUserInfo([FromRoute] string guid, [FromRoute] string ticket)
    {
        var user = await service.GetUserInfoAsync(guid, ticket);
        return user is null ? NotFound() : Ok(user);
    }
}
