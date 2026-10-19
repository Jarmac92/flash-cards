using FlashCards.Domain.Entities;

namespace FlashCards.Testing.TestData;

public static class CardFactory
{
    public static FlashCard ValidCard(
        Guid? id = null,
        string? name = null,
        DateTimeOffset? createdAt = null,
        DateTimeOffset? updatedAt = null,
        DateTimeOffset? deletedAt = null,
        long? version = null 
    ) => new()
    {
        Id = id ?? Guid.NewGuid(),
        Name = name ?? "default name",
        CreatedAt = createdAt ?? DateTimeOffset.UtcNow,
        UpdatedAt = updatedAt ?? DateTimeOffset.UtcNow,
        DeletedAt = deletedAt ?? null,
        Version = version ?? 1
    };
}