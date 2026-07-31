using FlashCards.Domain.Entities;

namespace FlashCards.Application.Decks.DTOs;

public class DeckSyncDto
{
    public required Deck Deck { get; set; }
    public DeckCard[] DeckCards { get; set; } = [];
    public DeckChild[] DeckChildren { get; set; } = [];
    public long? Sequence { get; set; }
}