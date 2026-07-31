using FlashCards.Application.Decks.Commands.DeleteDeckCards;
using FluentValidation;

namespace FlashCards.Application.Decks.Validators;

public class DeleteDeckCardsCommandValidator : AbstractValidator<DeleteDeckCardsCommand>
{
    public DeleteDeckCardsCommandValidator()
    {
        RuleFor(x => x.DeckCardIds)
            .NotEmpty();
        RuleForEach(x => x.DeckCardIds)
            .NotEmpty();
        RuleFor(x => x.DeckId)
            .NotEmpty();
    }
}