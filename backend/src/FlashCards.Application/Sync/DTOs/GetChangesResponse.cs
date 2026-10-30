using FlashCards.Domain.Entities;

namespace FlashCards.Application.Sync.DTOs;

public class GetChangesResponse
{
    public IReadOnlyList<SyncChange> Changes { get; set; } = [];
    public bool NeedFullSync { get; set; }
}