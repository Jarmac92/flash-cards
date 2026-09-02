using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlashCards.Infrastructure.Persistence.Repositories;

public class DeckCardRepository : IDeckCardRepository
{
    private readonly AppDbContext _db;

    public DeckCardRepository(
        AppDbContext db
    )
    {
        _db = db;
    }

    public async Task<DeckCard[]> AddDeckCardsAsync(DeckCard[] deckCards, CancellationToken ct)
    {
        await _db.DeckCards.AddRangeAsync(deckCards, ct);

        return deckCards;
    }

    public async Task<DeckCard[]?> EditDeckCardsByCardAsync(
        Guid cardId,
        DeckCard[] updates,
        CancellationToken ct
    )
    {
        if (updates.Any(dc => dc.CardId != cardId))
        {
            return null;
        }

        var deckIds = updates
            .Select(dc => dc.DeckId)
            .Distinct()
            .ToArray();

        if (deckIds.Length != updates.Length)
        {
            return null;
        }

        var dbDeckCards = await _db.DeckCards
            .Where(dc =>
                dc.CardId == cardId &&
                deckIds.Contains(dc.DeckId))
            .ToArrayAsync(ct);

        return ApplyDeckCardUpdates(dbDeckCards, updates);
    }

    public async Task<DeckCard[]?> EditDeckCardsByDeckAsync(
        Guid deckId,
        DeckCard[] updates,
        CancellationToken ct
    )
    {
        if (updates.Any(dc => dc.DeckId != deckId))
        {
            return null;
        }

        var cardIds = updates
            .Select(dc => dc.CardId)
            .Distinct()
            .ToArray();

        if (cardIds.Length != updates.Length)
        {
            return null;
        }

        var dbDeckCards = await _db.DeckCards
            .Where(dc =>
                dc.DeckId == deckId &&
                cardIds.Contains(dc.CardId))
            .ToArrayAsync(ct);

        return ApplyDeckCardUpdates(dbDeckCards, updates);
    }

    private static DeckCard[]? ApplyDeckCardUpdates(
        DeckCard[] dbDeckCards,
        DeckCard[] updates
    )
    {
        if (dbDeckCards.Length != updates.Length)
        {
            return null;
        }

        var updatesByKey = updates.ToDictionary(
            dc => (dc.DeckId, dc.CardId));

        foreach (var dbDeckCard in dbDeckCards)
        {
            if (!updatesByKey.TryGetValue(
                    (dbDeckCard.DeckId, dbDeckCard.CardId),
                    out var update))
            {
                return null;
            }

            dbDeckCard.Difficulty = update.Difficulty;
            dbDeckCard.Position = update.Position;
        }

        return dbDeckCards;
    }

    public Task<bool> DeleteDeckCardsByCardAsync(
        Guid cardId,
        Guid[] deckIds,
        CancellationToken ct
    )
    {
        var distinctDeckIds = deckIds.Distinct().ToArray();

        return DeleteDeckCardsAsync(
            query: _db.DeckCards.Where(dc =>
                dc.CardId == cardId &&
                distinctDeckIds.Contains(dc.DeckId)),
            expectedCount: distinctDeckIds.Length,
            ct);
    }

    public Task<bool> DeleteDeckCardsByDeckAsync(
        Guid deckId,
        Guid[] cardIds,
        CancellationToken ct
    )
    {
        var distinctCardIds = cardIds.Distinct().ToArray();

        return DeleteDeckCardsAsync(
            query: _db.DeckCards.Where(dc =>
                dc.DeckId == deckId &&
                distinctCardIds.Contains(dc.CardId)),
            expectedCount: distinctCardIds.Length,
            ct);
    }

    private async Task<bool> DeleteDeckCardsAsync(
        IQueryable<DeckCard> query,
        int expectedCount,
        CancellationToken ct
    )
    {
        if (expectedCount == 0)
        {
            return true;
        }

        var deckCards = await query.ToListAsync(ct);

        if (deckCards.Count != expectedCount)
        {
            return false;
        }

        _db.DeckCards.RemoveRange(deckCards);

        return true;
    }

    public async Task<DeckCard?> GetDeckCardAsync(Guid deckId, Guid cardId, CancellationToken ct)
    {
        return await _db.DeckCards.Where(dc => dc.CardId == cardId && dc.DeckId == deckId).FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<DeckCard>> GetDeckCardsAsync(Guid[] deckIds, Guid[] cardIds, CancellationToken ct)
    {
        return await _db.DeckCards
            .Where(dc =>
                (deckIds.Length > 0 && deckIds.Contains(dc.DeckId)) ||
                (cardIds.Length > 0 && cardIds.Contains(dc.CardId)))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<DeckCard>> GetAllDeckCardsAsync(CancellationToken ct)
    {
        return await _db.DeckCards.AsNoTracking().ToListAsync(ct);
    }
}