using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;

namespace FlashCards.Testing.TestData;

public static class DeckFactory
{
    public static Deck ValidDeck(
        Guid? id = null,
        string? name = null,
        string? description = null,
        DeckType? deckType = null,
        DateTimeOffset? createdAt = null,
        DateTimeOffset? updatedAt = null,
        DateTimeOffset? deletedAt = null,
        long? version = null
    ) => new()
    {
        Id = id ?? Guid.NewGuid(),
        Name = name ?? "default name",
        Description = description ?? null,
        Type = deckType ?? DeckType.Deck,
        CreatedAt = createdAt ?? DateTimeOffset.UtcNow,
        UpdatedAt = updatedAt ?? DateTimeOffset.UtcNow,
        DeletedAt = deletedAt ?? null,
        Version = version ?? 1
    };
}