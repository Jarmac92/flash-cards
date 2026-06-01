using FlashCards.Domain.Entities;

namespace FlashCards.Application.Sync.Queries.GetChanges;

public class GetChangesResponse
{
    public IReadOnlyList<SyncChange> Changes { get; set; } = [];
    public bool NeedFullSync { get; set; }
}