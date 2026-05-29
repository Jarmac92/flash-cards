using FlashCards.Domain.Entities;

namespace FlashCards.Application.Interfaces;

public interface ISyncRepository
{
    Task<IReadOnlyList<SyncChange>> GetChangesFromSequenceAsync(long fromSequence, CancellationToken ct = default);
    Task<SyncChange?> GetChangeBySequenceAsync(long sequence, CancellationToken ct = default);
    Task AddSyncChangeAsync(SyncChange change, CancellationToken ct = default);
    Task<long> GetLatestSequenceAsync(CancellationToken ct = default);
}