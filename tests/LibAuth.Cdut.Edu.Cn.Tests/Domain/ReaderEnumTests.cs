using LibAuth.Cdut.Edu.Cn.Domain.Readers;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Domain;

public class ReaderEnumTests
{
    [Theory]
    [InlineData(ReaderQueryType.CardNumber, "1")]
    [InlineData(ReaderQueryType.Account, "2")]
    [InlineData(ReaderQueryType.ReaderNumber, "3")]
    [InlineData(ReaderQueryType.IdCard, "4")]
    [InlineData(ReaderQueryType.DynamicQrCode, "5")]
    public void ReaderQueryType_ToLspCode_ReturnsExpected(ReaderQueryType type, string expected)
        => Assert.Equal(expected, type.ToLspCode());

    [Theory]
    [InlineData(CredentialType.ReaderAccount, "01")]
    [InlineData(CredentialType.ReaderBarcode, "02")]
    [InlineData(CredentialType.IdCard, "03")]
    [InlineData(CredentialType.CitizenCard, "04")]
    [InlineData(CredentialType.SocialSecurityCard, "05")]
    public void CredentialType_ToLspCode_ReturnsExpected(CredentialType type, string expected)
        => Assert.Equal(expected, type.ToLspCode());

    [Fact]
    public void ReaderQuery_CreateWithEnum_ProducesSameQueryAsStringOverload()
    {
        var fromEnum = ReaderQuery.Create(ReaderQueryType.Account, " 202510130308 ", " ", false);
        var fromString = ReaderQuery.Create("2", "202510130308", null, false);
        Assert.Equal(fromString, fromEnum);
    }
}
