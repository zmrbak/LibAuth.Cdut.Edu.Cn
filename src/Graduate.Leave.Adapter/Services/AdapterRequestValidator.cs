using Graduate.Leave.Adapter.Configuration;
using Microsoft.Extensions.Options;

namespace Graduate.Leave.Adapter.Services;

/// <summary>校验适配器专属参数（密钥、离校模式）并把离校模式映射为下游语义值。</summary>
public sealed class AdapterRequestValidator(IOptions<LeaveAdapterOptions> options)
{
    private readonly LeaveAdapterOptions _options = options.Value;

    /// <summary>校验密钥与离校模式；通过后返回下游 <c>mode</c>，否则返回 null。</summary>
    public string? Validate(string? key, string? leaveMode)
        => key == _options.ApiKey
            ? leaveMode switch
            {
                "1" => "normal",
                "2" => "withoutThesis",
                _ => null
            }
            : null;
}
