using FluentValidation;

namespace LibAuth.Cdut.Edu.Cn.Application.XiJia.Queries.GetXiJiaCardByUserName;

/// <summary>按姓名查询一卡通信息的参数校验器。</summary>
public sealed class GetXiJiaCardByUserNameQueryValidator : AbstractValidator<GetXiJiaCardByUserNameQuery>
{
    public GetXiJiaCardByUserNameQueryValidator()
    {
        RuleFor(query => query.UserName).NotEmpty().WithMessage("参数不足或参数异常");
    }
}
