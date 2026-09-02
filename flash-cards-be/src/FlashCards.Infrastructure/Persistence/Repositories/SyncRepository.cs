using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlashCards.Infrastructure.Persistence.Repositories;

public class SyncRepository : ISyncRepository
{
    private readonly AppDbContext _db;

    public SyncRepository(
        AppDbContext db
    )
    {
        _db = db;
    }

    public async Task<bool> CanSyncFromSequenceAsync(long sequence, CancellationToken ct = default)
    {
        var oldestSequence = await _db.SyncChanges
            .AsNoTracking()
            .MinAsync(sc => (long?)sc.Sequence, ct);

        return oldestSequence is null || sequence >= oldestSequence - 1;
    }

    public async Task<SyncChange?> GetChangeBySequenceAsync(long sequence, CancellationToken ct = default)
    {
        return await _db.SyncChanges.AsNoTracking().FirstOrDefaultAsync(sc => sc.Sequence == sequence, ct);
    }

    public async Task<IReadOnlyList<SyncChange>> GetChangesFromSequenceAsync(long fromSequence, CancellationToken ct = default)
    {
        return await _db.SyncChanges.AsNoTracking().Where(sc => sc.Sequence > fromSequence).OrderBy(sc => sc.Sequence).ToListAsync(ct);
    }

    public async Task<long> GetLatestSequenceAsync(CancellationToken ct = default)
    {
        return await _db.SyncChanges.MaxAsync(sc => (long?)sc.Sequence, ct) ?? 0;
    }

    public async Task AddSyncChangeAsync(SyncChange change, CancellationToken ct = default)
    {
        await _db.SyncChanges.AddAsync(change, ct);
    }

    public async Task AddSyncChangesAsync(SyncChange[] changes, CancellationToken ct = default)
    {
        await _db.SyncChanges.AddRangeAsync(changes, ct);
    }
}