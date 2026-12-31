namespace LibAuth.Cdut.Edu.Cn.Application.Common;

/// <summary>统一格式化来自 LSP 的失败原因：过滤上游无意义英文并标注「LSP」系统来源。</summary>
public static class LspFailureMessage
{
    /// <summary>
    /// 过滤上游无意义的英文提示（如 Spring 的 "No message available"）并回退到默认原因，
    /// 再确保文案标注了「LSP」系统来源（已含则不重复添加）。
    /// </summary>
    public static string Format(string? message, string fallback)
    {
        var text = string.IsNullOrWhiteSpace(message) ||
                   string.Equals(message.Trim(), "No message available", StringComparison.OrdinalIgnoreCase)
            ? fallback
            : message.Trim();
        return text.Contains("LSP", StringComparison.OrdinalIgnoreCase) ? text : $"LSP {text}";
    }
}
