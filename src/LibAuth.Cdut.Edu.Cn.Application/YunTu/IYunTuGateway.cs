using LibAuth.Cdut.Edu.Cn.Application.Common;
using LibAuth.Cdut.Edu.Cn.Domain.YunTu;

namespace LibAuth.Cdut.Edu.Cn.Application.YunTu;

/// <summary>
/// 云图读者信息查询网关端口。
/// <para>
/// Infrastructure 层由 <c>YunTuReaderInfoGateway</c> 实现，负责调用 LSP 并做字段映射；
/// 响应缓存统一由 <c>LibspApiClient</c> 出口提供，<c>useCache</c> 透传至该缓存层。
/// </para>
/// </summary>
public interface IYunTuGateway
{
    /// <summary>
    /// 按卡号查询读者信息（LSP 查询类型 1）。
    /// </summary>
    /// <param name="cardMac">已校验的卡号。</param>
    /// <param name="useCache">
    /// true：优先读取缓存，未命中再查询后端；
    /// false：跳过缓存读取直接查询后端，但成功结果仍会写入缓存。
    /// </param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task<ApiResponse<YunTuReaderDto>> GetCardInfoAsync(
        CardMac cardMac,
        bool useCache = true,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 按读者编号查询读者信息（LSP 查询类型 2）。
    /// </summary>
    /// <param name="readerId">已校验的读者编号。</param>
    /// <param name="useCache">缓存读取策略，同 <see cref="GetCardInfoAsync"/>。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task<ApiResponse<YunTuReaderDto>> GetReaderInfoAsync(
        ReaderId readerId,
        bool useCache = true,
        CancellationToken cancellationToken = default);
}
