using LibAuth.Cdut.Edu.Cn.Api.Filters;
using LibAuth.Cdut.Edu.Cn.Application.Common;
using LibAuth.Cdut.Edu.Cn.Application.Graduation;
using LibAuth.Cdut.Edu.Cn.Domain.Graduation;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace LibAuth.Cdut.Edu.Cn.Api.Controllers;

/// <summary>
/// 毕业离校审核接口。
/// <para>
/// <c>POST /Graduation</c> 接收标准 JSON 请求体，审核通过时执行更新（写读者扩展字段、注销读者证），
/// 响应采用统一格式 <c>{"code", "msg", "data"}</c>。
/// </para>
/// </summary>
[ApiController]
[Route("/Graduation")]
[IpWhitelist]
public sealed class GraduationController(ISender sender) : ControllerBase
{
    /// <summary>执行毕业离校审核，通过时更新读者扩展字段并注销读者证。</summary>
    /// <param name="request">审核请求体。</param>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<GraduationCheckDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<GraduationCheckDto>>> Update(
        [FromBody] UpdateGraduationRequest? request,
        CancellationToken cancellationToken = default)
    {
        var response = await sender.Send(
            new CheckGraduationQuery(
                request?.ReaderId,
                request?.Name,
                request?.Mode ?? GraduationModeType.Normal,
                request?.UseCache ?? true),
            cancellationToken);
        return Ok(response);
    }
}
