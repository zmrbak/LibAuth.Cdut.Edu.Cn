using FluentValidation;
using LibAuth.Cdut.Edu.Cn.Domain.Graduation;

namespace LibAuth.Cdut.Edu.Cn.Application.Graduation;

/// <summary>
/// 离校审核查询的 FluentValidation 校验器，由 MediatR <c>ValidationBehavior</c> 自动执行。
/// <para>
/// 校验 ReaderId、Name 必填且长度合规，Mode 为已定义的 <see cref="GraduationModeType"/> 枚举值（空则默认正常离校）；
/// 统一返回单条错误消息，由 Api 层映射为 msg「参数不足或参数异常」。
/// </para>
/// </summary>
public sealed class CheckGraduationQueryValidator : AbstractValidator<CheckGraduationQuery>
{
    private static readonly string ParamErrorMessage = GraduationMessages.InvalidParams;

    public CheckGraduationQueryValidator()
    {
        RuleFor(query => query)
            .Must(query =>
            {
                var readerId = query.ReaderId;
                var name = query.Name;

                return !string.IsNullOrWhiteSpace(readerId)
                    && !string.IsNullOrWhiteSpace(name)
                    && readerId.Length >= 4 && readerId.Length <= 40
                    && name.Length <= 80
                    && Enum.IsDefined(query.Mode);
            })
            .WithMessage(ParamErrorMessage);
    }
}
