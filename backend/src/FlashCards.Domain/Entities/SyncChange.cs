using FlashCards.Domain.Enums;

namespace FlashCards.Domain.Entities;

public class SyncChange
{
    public long Sequence { get; set; }
    public EntityType EntityType { get; set; }
    public Guid EntityId { get; set; }
    public Operation Operation { get; set; }
    public DateTimeOffset ChangedAt { get; set; }
}