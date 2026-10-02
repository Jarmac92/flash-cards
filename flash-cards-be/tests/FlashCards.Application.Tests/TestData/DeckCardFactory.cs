using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;

namespace FlashCards.Application.Tests.TestData;

public static class DeckCardFactory
{
    public static DeckCard ValidDeckCard(
        Guid? cardId = null,
        Guid? deckId = null,
        int? position = null,
        CardDifficulty? difficulty = null
    ) => new()
    {
        CardId = cardId ?? Guid.NewGuid(),
        DeckId = deckId ?? Guid.NewGuid(),
        Position = position ?? 0,
        Difficulty = difficulty ?? CardDifficulty.Easy
    };
}