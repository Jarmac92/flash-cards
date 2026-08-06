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
            [progress.CardId, progress.DeckId, progress.DeckListId],
            ct);

        if (dbProgress is null)
        {
            return null;
        }

        dbProgress.Interval = progress.Interval;
        dbProgress.IntervalUnit = progress.IntervalUnit;
        dbProgress.LastReviewed = progress.LastReviewed;
        dbProgress.NextReview = progress.NextReview;
        dbProgress.ReviewCount = progress.ReviewCount;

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

    public async Task<CardProgress[]?> EditCardProgressByDeckAsync(Guid deckId, Guid deckListId, CardProgress[] progress, CancellationToken ct)
    {
        if (progress.Any(p =>
            p.DeckId != deckId ||
            p.DeckListId != deckListId))
        {
            return null;
        }

        var cardIds = progress
            .Select(p => p.CardId)
            .Distinct()
            .ToArray();

        if (cardIds.Length != progress.Length)
        {
            return null;
        }

        var dbProgress = await _db.Progress
            .Where(p =>
                p.DeckId == deckId &&
                p.DeckListId == deckListId &&
                cardIds.Contains(p.CardId))
            .ToArrayAsync(ct);

        if (dbProgress.Length != progress.Length)
        {
            return null;
        }

        var updatesByCardId = progress.ToDictionary(p => p.CardId);

        foreach (var dbCardProgress in dbProgress)
        {
            if (!updatesByCardId.TryGetValue(
                    dbCardProgress.CardId,
                    out var update))
            {
                return null;
            }

            dbCardProgress.Interval = update.Interval;
            dbCardProgress.IntervalUnit = update.IntervalUnit;
            dbCardProgress.LastReviewed = update.LastReviewed;
            dbCardProgress.NextReview = update.NextReview;
            dbCardProgress.ReviewCount = update.ReviewCount;
        }

        return dbProgress;
    }

    public async Task<bool> DeleteIndividualCardProgressAsync(
        Guid cardId,
        Guid deckId,
        Guid deckListId,
        CancellationToken ct
    )
    {
        var progress = await _db.Progress.FindAsync(
            [cardId, deckId, deckListId],
            ct);

        if (progress is null)
        {
            return false;
        }

        _db.Progress.Remove(progress);

        return true;
    }

    public Task<bool> DeleteCardProgressByCardAsync(
        Guid cardId,
        CancellationToken ct
    )
    {
        return DeleteCardProgressAsync(
            _db.Progress.Where(p => p.CardId == cardId),
            ct);
    }

    public Task<bool> DeleteCardProgressByDeckAsync(
        Guid deckId,
        CancellationToken ct
    )
    {
        return DeleteCardProgressAsync(
            _db.Progress.Where(p => p.DeckId == deckId),
            ct);
    }

    public Task<bool> DeleteCardProgressByDeckListAsync(
        Guid deckListId,
        CancellationToken ct
    )
    {
        return DeleteCardProgressAsync(
            _db.Progress.Where(p => p.DeckListId == deckListId),
            ct);
    }

    private async Task<bool> DeleteCardProgressAsync(
        IQueryable<CardProgress> query,
        CancellationToken ct
    )
    {
        var progress = await query.ToListAsync(ct);

        if (progress.Count == 0)
        {
            return true;
        }

        _db.Progress.RemoveRange(progress);

        return true;
    }

    public async Task<CardProgress?> GetIndividualCardProgressAsync(
        Guid cardId,
        Guid deckId,
        Guid deckListId,
        CancellationToken ct
    )
    {
        var dbProgress = await _db.Progress.AsNoTracking().FirstOrDefaultAsync(p => p.CardId == cardId && p.DeckId == deckId && p.DeckListId == deckListId, ct);

        if (dbProgress is null)
        {
            return null;
        }

        return dbProgress;
    }

    public async Task<IReadOnlyList<CardProgress>> GetCardProgressAsync(
        Guid[] cardIds,
        Guid[] deckIds,
        Guid[] deckListIds,
        CancellationToken ct)
    {
        if (cardIds.Length == 0 &&
            deckIds.Length == 0 &&
            deckListIds.Length == 0)
        {
            return [];
        }

        return await _db.Progress
            .AsNoTracking()
            .Where(p =>
                (cardIds.Length == 0 || cardIds.Contains(p.CardId)) &&
                (deckIds.Length == 0 || deckIds.Contains(p.DeckId)) &&
                (deckListIds.Length == 0 || deckListIds.Contains(p.DeckListId)))
            .ToListAsync(ct);
    }
}