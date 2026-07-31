using FlashCards.Domain.Entities;

namespace FlashCards.Api.DeckCards.DTOs;

public class DeckCardsRequest
{
    public required DeckCard[] DeckCards { get; set; }
}