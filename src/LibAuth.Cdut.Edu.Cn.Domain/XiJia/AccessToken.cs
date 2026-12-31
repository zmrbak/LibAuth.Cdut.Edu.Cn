namespace LibAuth.Cdut.Edu.Cn.Domain.XiJia;

/// <summary>一卡通认证接口返回的 access_token 信封。</summary>
public class AccessToken
{
    public int code { get; set; }
    public string message { get; set; } = default!;
    public string description { get; set; } = default!;
    public string uuid { get; set; } = default!;
    public Result result { get; set; } = default!;
}
