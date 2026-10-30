using FlashCards.Domain.Entities;

namespace FlashCards.Testing.TestData;

public static class DeckUpdateFactory
{
    public static DeckUpdate ValidDeckUpdate(
        DeckCard[]? deckCards = null,
        DeckChild[]? deckChildren = null
    ) => new()
    {
        DeckCards = deckCards ?? [],
        DeckChildren = deckChildren ?? []
    };
}