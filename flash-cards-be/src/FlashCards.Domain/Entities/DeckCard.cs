using FlashCards.Domain.Enums;

namespace FlashCards.Domain.Entities;

public class DeckCard
{
    public Guid DeckId { get; set; }
    public Guid CardId { get; set; }
    public int Position { get; set; }
    public CardDifficulty Difficulty { get; set; }
}