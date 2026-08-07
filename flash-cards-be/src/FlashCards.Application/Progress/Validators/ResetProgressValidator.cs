using FlashCards.Application.Progress.Commands.ResetProgress;
using FluentValidation;

namespace FlashCards.Application.Progress.Validators;

public class ResetProgressCommandValidator : AbstractValidator<ResetProgressCommand>
{
    public ResetProgressCommandValidator()
    {
        RuleFor(x => x.DeckId)
            .NotEmpty();

        RuleFor(x => x.NextReview)
            .Must(x => x.Offset == TimeSpan.Zero)
            .WithMessage("Next Review must be in UTC.");
    }
}