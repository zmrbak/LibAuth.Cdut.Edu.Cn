using LibAuth.Cdut.Edu.Cn.Application.Common;
using LibAuth.Cdut.Edu.Cn.Domain.Graduation;
using MediatR;

namespace LibAuth.Cdut.Edu.Cn.Application.Graduation;

/// <summary>毕业离校审核查询，审核通过时执行写扩展字段与读者证注销。</summary>
/// <param name="ReaderId">读者编号/账号。</param>
/// <param name="Name">姓名。</param>
/// <param name="Mode">离校模式，缺省默认 <see cref="GraduationModeType.Normal"/>（正常离校）。</param>
/// <param name="UseCache">是否优先读取 LSP 响应缓存；false 时跳过读取并刷新。</param>
public sealed record CheckGraduationQuery(
    string? ReaderId,
    string? Name,
    GraduationModeType Mode = GraduationModeType.Normal,
    bool UseCache = true) : IRequest<ApiResponse<GraduationCheckDto>>;
