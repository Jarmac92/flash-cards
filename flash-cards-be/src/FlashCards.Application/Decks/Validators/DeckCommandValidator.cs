using FlashCards.Application.Decks.Interfaces;
using FluentValidation;

namespace FlashCards.Application.Decks.Validators;

public class DeckCommandValidator<T> : AbstractValidator<T> where T : IDeckCommand
{
    public DeckCommandValidator()
    {
        RuleFor(x => x.Deck)
            .NotNull()
            .SetValidator(new DeckValidator());
    }
}