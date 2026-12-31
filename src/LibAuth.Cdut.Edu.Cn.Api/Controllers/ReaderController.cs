using LibAuth.Cdut.Edu.Cn.Api.Filters;
using LibAuth.Cdut.Edu.Cn.Application.Common;
using LibAuth.Cdut.Edu.Cn.Application.Readers;
using LibAuth.Cdut.Edu.Cn.Application.Readers.Queries.GetReaderDetail;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace LibAuth.Cdut.Edu.Cn.Api.Controllers;

/// <summary>
/// LSP 详细读者信息查询接口。
/// <para>
/// <c>GET /Reader?readerId=...</c> 按读者账号只读查询 LSP 详细读者信息（含扩展属性与地址），
/// 响应采用统一格式 <c>{"code", "msg", "data"}</c>。
/// </para>
/// </summary>
[ApiController]
[Route("/Reader")]
[IpWhitelist]
public sealed class ReaderController(ISender sender) : ControllerBase
{
    /// <summary>按读者账号只读查询 LSP 详细读者信息（含扩展属性）。</summary>
    /// <param name="readerId">读者编号/账号。</param>
    /// <param name="useCache">是否优先读取缓存；false 时跳过读取并刷新，默认 true。</param>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<ReaderDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<ReaderDetailDto>>> GetDetail(
        [FromQuery(Name = "readerId")] string? readerId,
        [FromQuery(Name = "useCache")] bool useCache = true,
        CancellationToken cancellationToken = default)
    {
        var response = await sender.Send(new GetReaderDetailQuery(readerId, useCache), cancellationToken);
        return Ok(response);
    }
}
