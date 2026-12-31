namespace LibAuth.Cdut.Edu.Cn.Application.Readers;

/// <summary>
/// 读者缓存失效端口：当读者状态发生变更（如注销成功）时，立即清除该读者相关的全部 LSP 缓存。
/// </summary>
public interface IReaderCacheInvalidator
{
    /// <summary>按读者账号/标识失效其关联的全部缓存。</summary>
    /// <param name="userKey">读者账号或标识（如 primaryId / accountId）。</param>
    void Invalidate(string userKey);
}
