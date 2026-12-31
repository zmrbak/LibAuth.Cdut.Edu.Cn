namespace LibAuth.Cdut.Edu.Cn.Domain.XiJia;

/// <summary>一卡通令牌结果（含过期判定）。</summary>
public class Result
{
    public string access_token { get; set; } = default!;
    public string token_type { get; set; } = default!;
    public int expires_in { get; set; }
    public string scope { get; set; } = default!;
    public string license { get; set; } = default!;
    public DateTime request_at { get; } = DateTime.Now;
    public bool expired => request_at.AddSeconds(expires_in) >= DateTime.Now;
}
