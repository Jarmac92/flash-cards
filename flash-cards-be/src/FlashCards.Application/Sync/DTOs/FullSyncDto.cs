using FlashCards.Domain.Entities;

namespace FlashCards.Application.Sync.DTOs;

public class FullSyncDto
{
    public FlashCard[] Cards { get; set; } = [];
    public CardBlock[] Blocks { get; set; } = [];
    public Deck[] Decks { get; set; } = [];
    public DeckCard[] DeckCards { get; set; } = [];
    public DeckChild[] DeckChildren { get; set; } = [];
    public CardProgress[] CardProgresses { get; set; } = [];
    public long? Sequence { get; set; }
}