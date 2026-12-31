using FluentValidation;
using LibAuth.Cdut.Edu.Cn.Application.XiJia.Queries.GetXiJiaCardByNumber;
using LibAuth.Cdut.Edu.Cn.Application.XiJia.Queries.GetXiJiaCardByPhysicalCard;
using LibAuth.Cdut.Edu.Cn.Application.XiJia.Queries.GetXiJiaCardByUserName;
using Xunit;

namespace LibAuth.Cdut.Edu.Cn.Tests.Application;

/// <summary>一卡通三个 Query 的参数校验器测试。</summary>
public class XiJiaQueryValidatorTests
{
    [Fact]
    public void Validators_ShouldRejectEmptyKey()
    {
        Assert.Throws<ValidationException>(() =>
            new GetXiJiaCardByNumberQueryValidator().ValidateAndThrow(new GetXiJiaCardByNumberQuery("")));
        Assert.Throws<ValidationException>(() =>
            new GetXiJiaCardByUserNameQueryValidator().ValidateAndThrow(new GetXiJiaCardByUserNameQuery("")));
        Assert.Throws<ValidationException>(() =>
            new GetXiJiaCardByPhysicalCardQueryValidator().ValidateAndThrow(new GetXiJiaCardByPhysicalCardQuery("")));
    }

    [Fact]
    public void Validators_ShouldPassNonEmptyKey()
    {
        new GetXiJiaCardByNumberQueryValidator().ValidateAndThrow(new GetXiJiaCardByNumberQuery("123"));
        new GetXiJiaCardByUserNameQueryValidator().ValidateAndThrow(new GetXiJiaCardByUserNameQuery("张三"));
        new GetXiJiaCardByPhysicalCardQueryValidator().ValidateAndThrow(new GetXiJiaCardByPhysicalCardQuery("AAC68DE"));
    }
}
