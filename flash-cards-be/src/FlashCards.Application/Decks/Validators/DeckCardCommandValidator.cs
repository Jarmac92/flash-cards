using FlashCards.Application.Cards.Validators;
using FlashCards.Application.Decks.Interfaces;
using FluentValidation;

namespace FlashCards.Application.Decks.Validators;

public class DeckCardCommandValidator<T> : AbstractValidator<T> where T : IDeckCardCommand
{
    public DeckCardCommandValidator()
    {
        RuleFor(x => x.DeckCards)
            .NotEmpty();
        RuleForEach(x => x.DeckCards)
            .SetValidator(new DeckCardValidator());
        RuleFor(x => x.DeckId)
            .NotEmpty();
        RuleFor(x => x.DeckCards)
            .Must((command, cards) => cards.All(b => b.DeckId == command.DeckId))
            .WithMessage("All deck cards must belong to the deck.");
    }
}