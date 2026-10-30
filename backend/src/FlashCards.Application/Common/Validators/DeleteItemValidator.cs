using FlashCards.Application.Common.DTOs;
using FluentValidation;

namespace FlashCards.Application.Common.Validators;
public class DeleteItemValidator : AbstractValidator<DeleteItem>
{
    public DeleteItemValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
        RuleFor(x => x.Version)
            .GreaterThanOrEqualTo(1);
    }
}