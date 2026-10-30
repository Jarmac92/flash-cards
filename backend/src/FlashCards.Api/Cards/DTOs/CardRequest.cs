using FlashCards.Domain.Entities;

namespace FlashCards.Api.Cards.DTOs;

public class CardRequest
{
    public required FlashCard Card { get; set; }
    public CardBlock[] Blocks { get; set; } = [];
    public DeckCard[] DeckCards { get; set; } = [];
}