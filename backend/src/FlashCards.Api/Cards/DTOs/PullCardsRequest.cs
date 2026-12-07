namespace FlashCards.Api.Cards.DTOs;

public class PullCardsRequest
{
    public Guid[] Ids { get; set; } = [];
}