using FlashCards.Domain.Enums;

namespace FlashCards.Domain.Entities;

public class CardProgress
{
    public Guid Id { get; set; }
    public Guid CardId { get; set; }
    public Guid DeckId { get; set; }
    public Guid DeckListId { get; set; } = Guid.Empty;
    public DateTimeOffset? LastReviewed { get; set; }
    public DateTimeOffset NextReview { get; set; }
    public int Interval { get; set; }
    public IntervalUnit IntervalUnit { get; set; }
    public int ReviewCount { get; set; }
    public long Version { get; set; }
}