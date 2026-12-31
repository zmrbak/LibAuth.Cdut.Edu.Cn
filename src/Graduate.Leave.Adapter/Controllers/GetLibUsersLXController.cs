using Graduate.Leave.Adapter.Filters;
using Graduate.Leave.Adapter.Models;
using Graduate.Leave.Adapter.Services;
using Microsoft.AspNetCore.Mvc;

namespace Graduate.Leave.Adapter.Controllers;

/// <summary>
/// 学校毕业生离校系统对接入口（对应原 GetLibUsersLX.asmx/GetUserInFoLX，通过 [IpWhitelist] 限制来源 IP）。
/// </summary>
[IpWhitelist]
[ApiController]
[Route("/GetLibUsersLX.asmx")]
public sealed class GetLibUsersLXController(LeaveAdapterService service) : ControllerBase
{
    /// <param name="studentNumber">学工号（原 n1）。</param>
    /// <param name="studentName">姓名（原 n2）。</param>
    /// <param name="key">请求密钥（原 n3）。</param>
    /// <param name="leaveMode">离校模式：1 正常离校、2 非正常离校（原 n4）。</param>
    /// <param name="useCache">是否优先读取 LSP 缓存；false 时跳过读取并刷新。</param>
    [HttpGet("GetUserInFoLX")]
    public async Task<ActionResult<LeaveAdapterResponse>> GetUserInFoLX(
        [FromQuery(Name = "n1")] string? studentNumber,
        [FromQuery(Name = "n2")] string? studentName,
        [FromQuery(Name = "n3")] string? key,
        [FromQuery(Name = "n4")] string? leaveMode,
        [FromQuery] bool useCache = true,
        CancellationToken cancellationToken = default)
    {
        var response = await service.HandleAsync(
            studentNumber, studentName, key, leaveMode, useCache, cancellationToken);
        return Ok(response);
    }
}
