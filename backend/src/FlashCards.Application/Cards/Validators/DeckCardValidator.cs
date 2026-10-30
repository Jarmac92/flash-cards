using FlashCards.Domain.Entities;
using FluentValidation;

namespace FlashCards.Application.Cards.Validators;
public class DeckCardValidator : AbstractValidator<DeckCard>
{
    public DeckCardValidator()
    {
        RuleFor(x => x.CardId)
            .NotEmpty();
        RuleFor(x => x.DeckId)
            .NotEmpty();
        RuleFor(x => x.Difficulty)
            .IsInEnum();
        RuleFor(x => x.Position)
            .GreaterThanOrEqualTo(0);
    }
}