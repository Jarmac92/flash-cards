using FlashCards.Domain.Entities;

namespace FlashCards.Api.Decks.DTOs;

public class DeckRequest
{
    public required Deck Deck { get; set; }
    public DeckCard[] DeckCards { get; set; } = [];
    public DeckChild[] DeckChildren { get; set; } = [];
}