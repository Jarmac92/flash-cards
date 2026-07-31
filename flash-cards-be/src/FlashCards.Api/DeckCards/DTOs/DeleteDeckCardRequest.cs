namespace FlashCards.Api.DeckCards.DTOs;

public class DeleteDeckCardsRequest
{
    public required Guid[] CardIds { get; set; }
}