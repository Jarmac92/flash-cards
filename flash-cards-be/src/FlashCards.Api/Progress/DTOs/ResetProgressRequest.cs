namespace FlashCards.Api.Progress.DTOs;

public class ResetProgressRequest
{
    public Guid DeckId;
    public Guid DeckListId;
    public DateTimeOffset NextReview;
}