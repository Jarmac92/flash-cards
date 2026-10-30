using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;

namespace FlashCards.Testing.TestData;

public static class SyncChangeFactory
{
    public static SyncChange ValidChange(
        long? sequence = null,
        EntityType? entityType = null,
        Guid? entityId = null,
        Operation? operation = null,
        DateTimeOffset? changedAt = null
    ) => new()
    {
        Sequence = sequence ?? 1,
        EntityType = entityType ?? EntityType.Deck,
        EntityId = entityId ?? Guid.NewGuid(),
        Operation = operation ?? Operation.Create,
        ChangedAt = changedAt ?? DateTimeOffset.UtcNow
    };
}