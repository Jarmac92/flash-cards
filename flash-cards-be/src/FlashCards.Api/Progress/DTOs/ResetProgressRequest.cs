namespace FlashCards.Api.Progress.DTOs;

public class ResetProgressRequest
{
    public Guid DeckId { get; set; }
    public Guid DeckListId { get; set; }
    public DateTimeOffset NextReview { get; set; }
}