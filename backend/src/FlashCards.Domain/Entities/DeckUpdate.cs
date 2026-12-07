namespace FlashCards.Domain.Entities;

public class DeckUpdate
{
    public required DeckCard[] DeckCards { get; init; }
    public required DeckChild[] DeckChildren { get; init; }
}