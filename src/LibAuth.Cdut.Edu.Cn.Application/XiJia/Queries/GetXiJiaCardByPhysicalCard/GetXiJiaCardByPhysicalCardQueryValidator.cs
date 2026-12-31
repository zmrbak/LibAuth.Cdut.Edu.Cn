using FluentValidation;

namespace LibAuth.Cdut.Edu.Cn.Application.XiJia.Queries.GetXiJiaCardByPhysicalCard;

/// <summary>按物理卡号查询一卡通信息的参数校验器。</summary>
public sealed class GetXiJiaCardByPhysicalCardQueryValidator : AbstractValidator<GetXiJiaCardByPhysicalCardQuery>
{
    public GetXiJiaCardByPhysicalCardQueryValidator()
    {
        RuleFor(query => query.CardMac).NotEmpty().WithMessage("参数不足或参数异常");
    }
}
