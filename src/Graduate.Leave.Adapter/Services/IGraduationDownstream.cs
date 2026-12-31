using Graduate.Leave.Adapter.Models;

namespace Graduate.Leave.Adapter.Services;

/// <summary>下游 /Graduation 调用端口。</summary>
public interface IGraduationDownstream
{
    /// <summary>POST {GraduationBaseUrl}/Graduation；请求失败或无法解析时返回 null。</summary>
    Task<GraduationDownstreamResponse?> PostGraduationAsync(
        string readerId,
        string name,
        string mode,
        bool useCache = true,
        CancellationToken cancellationToken = default);
}
