using FlashCards.Application.Progress.Commands.ReviewProgress;
using FluentValidation;

namespace FlashCards.Application.Progress.Validators;
public class ReviewProgressCommandValidator : AbstractValidator<ReviewProgressCommand>
{
    public ReviewProgressCommandValidator()
    {
        RuleFor(x => x.Progress)
            .NotNull()
            .SetValidator(new CardProgressValidator());

    }
}