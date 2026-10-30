using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FlashCards.Infrastructure.Persistence.Repositories;

public class ProgressRepository : IProgressRepository
{
    private readonly AppDbContext _db;

    public ProgressRepository(
        AppDbContext db
    )
    {
        _db = db;
    }

    public async Task<CardProgress[]> AddProgressAsync(CardProgress[] progress, CancellationToken ct)
    {
        await _db.Progress.AddRangeAsync(progress, ct);

        return progress;
    }

    public async Task<CardProgress?> EditIndividualCardProgressAsync(CardProgress progress, CancellationToken ct)
    {
        var dbProgress = await _db.Progress.FindAsync(
            [progress.Id],
            ct);

        if (dbProgress is null)
        {
            return null;
        }

        _db.Entry(dbProgress).Property(x => x.Version).OriginalValue = progress.Version;

        dbProgress.Interval = progress.Interval;
        dbProgress.IntervalUnit = progress.IntervalUnit;
        dbProgress.LastReviewed = progress.LastReviewed;
        dbProgress.NextReview = progress.NextReview;
        dbProgress.ReviewCount = progress.ReviewCount;
        dbProgress.Version++;

        return dbProgress;
    }

    public async Task<IReadOnlyList<CardProgress>> ResetCardProgressByDeckAsync(
        Guid deckId,
        Guid deckListId,
        DateTimeOffset nextReview,
        CancellationToken ct
    )
    {
        var progress = await _db.Progress
            .Where(p =>
                p.DeckId == deckId &&
                p.DeckListId == deckListId)
            .ToArrayAsync(ct);

        foreach (var item in progress)
        {
            item.LastReviewed = null;
            item.NextReview = nextReview;
            item.Interval = 0;
            item.IntervalUnit = IntervalUnit.Days;
            item.ReviewCount = 0;
        }

        return progress;
    }

    public async Task<CardProgress?> GetIndividualCardProgressAsync(
        Guid id,
        CancellationToken ct
    )
    {
        return await _db.Progress.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<IReadOnlyList<CardProgress>> GetCardProgressAsync(
        Guid[] ids,
        CancellationToken ct)
    {
        if (ids.Length == 0)
        {
            return [];
        }

        return await _db.Progress
            .AsNoTracking()
            .Where(p =>
                ids.Contains(p.Id))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<CardProgress>> GetAllCardProgressAsync(CancellationToken ct)
    {
        return await _db.Progress.AsNoTracking().ToListAsync(ct);
    }
}