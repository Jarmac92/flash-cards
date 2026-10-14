using FlashCards.Domain.Entities;

namespace FlashCards.Testing.TestData;

public static class CardUpdateFactory
{
    public static CardUpdate ValidCardUpdate(
        CardBlock[]? blocks = null,
        DeckCard[]? deckCards = null
    ) => new()
    {
        Blocks = blocks ?? [],
        DeckCards = deckCards ?? []
    };
}