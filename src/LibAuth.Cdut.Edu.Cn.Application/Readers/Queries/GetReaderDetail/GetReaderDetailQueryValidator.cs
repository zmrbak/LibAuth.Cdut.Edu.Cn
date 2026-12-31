using FluentValidation;

namespace LibAuth.Cdut.Edu.Cn.Application.Readers.Queries.GetReaderDetail;

/// <summary>详细读者信息查询的 FluentValidation 校验器，由 MediatR <c>ValidationBehavior</c> 自动执行。</summary>
public sealed class GetReaderDetailQueryValidator : AbstractValidator<GetReaderDetailQuery>
{
    public GetReaderDetailQueryValidator()
    {
        RuleFor(query => query.ReaderId)
            .Must(readerId => !string.IsNullOrWhiteSpace(readerId)
                && readerId.Length >= 4 && readerId.Length <= 40)
            .WithMessage("参数不足或参数异常");
    }
}
