namespace FlashCards.Domain.Entities;

public class CardUpdate
{
    public required CardBlock[] Blocks { get; init; }
    public required DeckCard[] DeckCards { get; init; }
}