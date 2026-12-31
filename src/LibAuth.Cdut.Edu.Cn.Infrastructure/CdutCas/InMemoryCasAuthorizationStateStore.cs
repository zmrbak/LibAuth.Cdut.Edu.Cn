using System.Collections;
using LibAuth.Cdut.Edu.Cn.Domain.CdutCas;

namespace LibAuth.Cdut.Edu.Cn.Infrastructure.CdutCas;

/// <summary>CAS 授权状态内存仓储：保持原有锁与过期语义。</summary>
public sealed class InMemoryCasAuthorizationStateStore : ICasAuthorizationStateStore
{
    private readonly List<CasOAuth2Model> states = [];

    public CasOAuth2Model Create(string redirectUri, DateTime now)
    {
        lock (((ICollection)states).SyncRoot)
        {
            var item = new CasOAuth2Model { RedirectUri = redirectUri };
            states.Add(item);
            return item;
        }
    }

    public CasOAuth2Model? Find(string id) => states.FirstOrDefault(s => s.Id == id);

    public void Remove(string id)
    {
        lock (((ICollection)states).SyncRoot)
        {
            states.RemoveAll(s => s.Id == id);
        }
    }

    public void RemoveExpired(DateTime now)
    {
        lock (((ICollection)states).SyncRoot)
        {
            states.RemoveAll(s => s.ExpiresIn < now);
        }
    }
}
