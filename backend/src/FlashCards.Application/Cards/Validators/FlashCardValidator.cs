using FlashCards.Domain.Entities;
using FluentValidation;

namespace FlashCards.Application.Cards.Validators;

public class FlashCardValidator : AbstractValidator<FlashCard>
{
    public FlashCardValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Card name is required.")
            .MaximumLength(FlashCardRules.NameMaximumLength).WithMessage($"Card name must be {FlashCardRules.NameMaximumLength} characters or fewer");
        RuleFor(x => x.Version)
            .GreaterThan(0)
            .WithMessage("A valid version is required.");
    }
}