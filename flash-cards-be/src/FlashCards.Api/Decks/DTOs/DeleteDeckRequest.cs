namespace FlashCards.Api.Decks.DTOs;

public class DeleteDeckRequest
{
    public Guid[] Ids { get; set; } = [];
}