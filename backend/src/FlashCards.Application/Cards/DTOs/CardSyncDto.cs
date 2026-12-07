using FlashCards.Domain.Entities;

namespace FlashCards.Application.Cards.DTOs;

public class CardSyncDto
{
    public required FlashCard Card { get; set; }
    public CardBlock[] Blocks { get; set; } = [];
    public DeckCard[] DeckCards { get; set; } = [];
    public long? Sequence { get; set; }
}