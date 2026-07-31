using FlashCards.Application.Cards.Validators;
using FlashCards.Application.Decks.Interfaces;
using FlashCards.Domain.Enums;
using FluentValidation;

namespace FlashCards.Application.Decks.Validators;

public class DeckCommandValidator<T> : AbstractValidator<T> where T : IDeckCommand
{
    public DeckCommandValidator()
    {
        RuleFor(x => x.Deck)
            .NotNull()
            .SetValidator(new DeckValidator());
        RuleForEach(x => x.DeckCards)
            .SetValidator(new DeckCardValidator());
        RuleForEach(x => x.DeckChildren)
            .SetValidator(new DeckChildValidator());
        RuleFor(x => x.DeckCards)
            .Must((command, cards) => cards.All(b => b.DeckId == command.Deck.Id))
            .WithMessage("All deck cards must belong to the deck.");
        RuleFor(x => x.DeckChildren)
            .Must((command, children) => children.All(b => b.ParentDeckId == command.Deck.Id))
            .WithMessage("All deck children must belong to the deck.");
        RuleFor(x => x.DeckCards)
            .Must(deckCards =>
                deckCards.Select(dc => dc.CardId).Distinct().Count() ==
                deckCards.Length)
            .WithMessage("A card cannot be assigned to the same deck more than once.");
        RuleFor(x => x.DeckChildren)
            .Must(deckChildren =>
                deckChildren.Select(dc => dc.ChildDeckId).Distinct().Count() ==
                deckChildren.Length)
            .WithMessage("A deck child cannot be assigned to the same deck more than once.");
        When(x => x.Deck.Type == DeckType.Deck, () =>
        {
            RuleFor(x => x.DeckChildren)
                .Empty()
                .WithMessage("A deck cannot contain sub decks.");
        });
        When(x => x.Deck.Type == DeckType.DeckList, () =>
        {
            RuleFor(x => x.DeckCards)
                .Empty()
                .WithMessage("A deck list cannot contain cards.");
        });
    }
}