namespace FlashCards.Api.Decks.DTOs;

public class PullDecksRequest
{
    public Guid[] Ids { get; set; } = [];
}