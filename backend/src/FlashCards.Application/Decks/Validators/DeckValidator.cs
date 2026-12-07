using FlashCards.Domain.Entities;
using FluentValidation;

namespace FlashCards.Application.Decks.Validators;
public class DeckValidator : AbstractValidator<Deck>
{
    public DeckValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Deck name is required.")
            .MaximumLength(DeckRules.NameMaximumLength).WithMessage($"Deck name must be {DeckRules.NameMaximumLength} characters or fewer");
        RuleFor(x => x.Description)
            .MaximumLength(DeckRules.DescriptionMaximumLength).WithMessage($"Deck description must be {DeckRules.DescriptionMaximumLength} characters or fewer")
            .When(x => !string.IsNullOrEmpty(x.Description));
        RuleFor(x => x.Type)
            .IsInEnum();
        RuleFor(x => x.Version)
            .GreaterThan(0)
            .WithMessage("A valid version is required.");
    }
}