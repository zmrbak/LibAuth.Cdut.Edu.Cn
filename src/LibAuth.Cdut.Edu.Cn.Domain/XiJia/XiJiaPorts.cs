namespace LibAuth.Cdut.Edu.Cn.Domain.XiJia;

/// <summary>一卡通查询种类（领域值对象）。</summary>
public sealed class CardQuery
{
    private CardQuery(string key, string value)
    {
        Key = key;
        Value = value;
    }

    public string Key { get; }
    public string Value { get; }

    public static CardQuery ByCardNumber(string value) => new("BH", value);
    public static CardQuery ByUserName(string value) => new("XM", value);

    public static CardQuery ByPhysicalCard(string cardMac, bool isHex)
    {
        var value = cardMac;
        if (isHex && ulong.TryParse(cardMac, System.Globalization.NumberStyles.HexNumber, null, out var macInt))
        {
            value = macInt.ToString();
        }
        return new CardQuery("KWLH", value);
    }
}

/// <summary>一卡通外部服务网关接口。</summary>
public interface IXiJiaGateway
{
    Task<string?> GetAccessTokenAsync(string key, string secret);
    Task<string?> QueryAsync(string accessToken, CardQuery query);
}

/// <summary>一卡通令牌提供器接口。</summary>
public interface IXiJiaTokenProvider
{
    Task<string> GetAccessTokenAsync(string key, string secret);
    void Invalidate();
}

/// <summary>一卡通配置快照。</summary>
public sealed class XiJiaSettings
{
    public string AppKey { get; init; } = default!;
    public string AppSecret { get; init; } = default!;
}
