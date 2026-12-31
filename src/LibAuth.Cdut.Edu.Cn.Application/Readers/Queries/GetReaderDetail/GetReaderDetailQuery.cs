using LibAuth.Cdut.Edu.Cn.Application.Common;
using MediatR;

namespace LibAuth.Cdut.Edu.Cn.Application.Readers.Queries.GetReaderDetail;

/// <summary>按读者账号只读查询 LSP 详细读者信息（含扩展属性与地址）。</summary>
/// <param name="ReaderId">读者编号/账号。</param>
/// <param name="UseCache">是否优先读取 LSP 缓存；false 时跳过读取并刷新。</param>
public sealed record GetReaderDetailQuery(string? ReaderId, bool UseCache = true)
    : IRequest<ApiResponse<ReaderDetailDto>>;
