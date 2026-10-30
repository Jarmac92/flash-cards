using FlashCards.Application.Cards.Interfaces;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using FluentValidation;

namespace FlashCards.Application.Cards.Validators;

public class CardCommandValidator<T> : AbstractValidator<T> where T : ICardCommand
{
    public CardCommandValidator()
    {
        RuleFor(x => x.Card)
            .NotNull()
            .SetValidator(new FlashCardValidator());
        RuleFor(x => x.Blocks)
            .NotNull()
            .Must(blocks => blocks.Length >= 2)
            .WithMessage("A card must have at least 2 blocks.")
            .Must(CheckSides)
            .WithMessage("A card must have a front and back side.");
        RuleForEach(x => x.Blocks)
            .SetValidator(new CardBlockValidator());
        RuleForEach(x => x.DeckCards)
            .SetValidator(new DeckCardValidator());
        RuleFor(x => x.Blocks)
            .Must((command, blocks) => blocks.All(b => b.CardId == command.Card.Id))
            .WithMessage("All blocks must belong to the card.");
        RuleFor(x => x.DeckCards)
            .Must((command, deckCards) => deckCards.All(dc => dc.CardId == command.Card.Id))
            .WithMessage("All deck cards must belong to the card.");
        RuleFor(x => x.DeckCards)
            .Must(deckCards =>
                deckCards.Select(dc => dc.DeckId).Distinct().Count() ==
                deckCards.Length)
            .WithMessage("A card cannot be assigned to the same deck more than once.");
    }

    private static bool CheckSides(CardBlock[]? blocks)
    {
        if (blocks is null) return false;

        return blocks.Any(b => b.Side == CardSide.Front)
            && blocks.Any(b => b.Side == CardSide.Back);
    }
}