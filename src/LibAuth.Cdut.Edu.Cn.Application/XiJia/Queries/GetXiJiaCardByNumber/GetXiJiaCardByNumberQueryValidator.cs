using FluentValidation;

namespace LibAuth.Cdut.Edu.Cn.Application.XiJia.Queries.GetXiJiaCardByNumber;

/// <summary>按学工号查询一卡通信息的参数校验器。</summary>
public sealed class GetXiJiaCardByNumberQueryValidator : AbstractValidator<GetXiJiaCardByNumberQuery>
{
    public GetXiJiaCardByNumberQueryValidator()
    {
        RuleFor(query => query.CardNumber).NotEmpty().WithMessage("参数不足或参数异常");
    }
}
