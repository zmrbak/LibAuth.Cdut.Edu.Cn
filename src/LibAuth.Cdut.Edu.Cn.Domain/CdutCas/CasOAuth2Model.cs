namespace LibAuth.Cdut.Edu.Cn.Domain.CdutCas;

/// <summary>CAS 授权状态（一次性票据回调关联）。</summary>
public class CasOAuth2Model
{
    public CasOAuth2Model()
    {
        ExpiresIn = DateTime.Now.AddMinutes(1);
        Id = Guid.NewGuid().ToString("N");
    }

    public string Id { get; }
    public string RedirectUri { get; set; } = default!;
    public DateTime ExpiresIn { get; }
}
