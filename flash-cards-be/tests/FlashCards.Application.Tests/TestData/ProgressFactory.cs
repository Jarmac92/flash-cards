using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;

namespace FlashCards.Application.Tests.TestData;

public static class ProgressFactory
{
    public static CardProgress ValidProgress(
        Guid? id = null,
        Guid? cardId = null,
        Guid? deckId = null,
        Guid? deckListId = null,
        DateTimeOffset? lastReviewed = null,
        DateTimeOffset? nextReview = null,
        int? interval = null,
        IntervalUnit? intervalUnit = null,
        int? reviewCount = null,
        long? version = null
    ) => new()
    {
        Id = id ?? Guid.NewGuid(),
        CardId = cardId ?? Guid.NewGuid(),
        DeckId = deckId ?? Guid.NewGuid(),
        DeckListId = deckListId ?? Guid.Empty,
        LastReviewed = lastReviewed ?? DateTimeOffset.UtcNow,
        NextReview = nextReview ?? DateTimeOffset.UtcNow.AddDays(1),
        Interval = interval ?? 1,
        IntervalUnit = intervalUnit ?? IntervalUnit.Days,
        ReviewCount = reviewCount ?? 0,
        Version = version ?? 1
    };
}