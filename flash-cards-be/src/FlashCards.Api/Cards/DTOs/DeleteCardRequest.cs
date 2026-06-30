namespace FlashCards.Api.Cards.DTOs;

public class DeleteCardRequest
{
    public Guid[] Ids { get; set; } = [];
}