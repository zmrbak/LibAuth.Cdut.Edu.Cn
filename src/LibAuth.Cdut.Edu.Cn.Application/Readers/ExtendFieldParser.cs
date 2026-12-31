namespace LibAuth.Cdut.Edu.Cn.Application.Readers;

/// <summary>读者扩展字段解析：把「注销状态」(id=199) 的 content 提取为 logoffStatus，并从列表中剔除该条。</summary>
public static class ExtendFieldParser
{
    /// <summary>承载离校自动注销标记的「注销状态」扩展字段 id。</summary>
    public const int LogoffStatusExtendFieldId = 199;

    /// <summary>
    /// 从扩展字段列表中解析 <c>logoffStatus</c> 并剔除 id=199 那条；
    /// 未找到时 <c>logoffStatus</c> 为 null 且原列表原样返回。
    /// </summary>
    public static string? ExtractLogoffStatus(
        IReadOnlyList<ExtendFieldItem> items, out IReadOnlyList<ExtendFieldItem> remainingFields)
    {
        var logoffItem = items.FirstOrDefault(item => item.Id == LogoffStatusExtendFieldId);
        remainingFields = logoffItem is null
            ? items
            : items.Where(item => item.Id != LogoffStatusExtendFieldId).ToList();
        return logoffItem?.Content;
    }
}
