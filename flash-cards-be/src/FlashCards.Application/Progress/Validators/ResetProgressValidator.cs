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
            .NotEmpty()
                .WithMessage("Next Review is required.")
            .Must(x => x.Offset == TimeSpan.Zero)
                .WithMessage("Next Review must be in UTC.");
    }
}