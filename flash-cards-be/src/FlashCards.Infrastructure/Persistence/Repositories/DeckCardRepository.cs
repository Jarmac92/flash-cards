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

    public async Task<DeckCard[]?> EditDeckCardsAsync(Guid deckId, DeckCard[] deckCards, CancellationToken ct)
    {
        var cardIds = deckCards.Select(dc => dc.CardId).Distinct().ToArray();

        var dbDeckCards = await _db.DeckCards.Where(dc => dc.DeckId == deckId && cardIds.Contains(dc.CardId)).ToArrayAsync(ct);

        if (dbDeckCards.Length != cardIds.Length)
        {
            return null;
        }

        var updatesByCardId = deckCards.ToDictionary(dc => dc.CardId);

        foreach (var dbDeckCard in dbDeckCards)
        {
            var updated = updatesByCardId[dbDeckCard.CardId];

            dbDeckCard.Difficulty = updated.Difficulty;
            dbDeckCard.Position = updated.Position;
        }

        return dbDeckCards;
    }

    public async Task<DeckCard[]?> EditDeckCardsAsync(
        DeckCard[] deckCards,
        CancellationToken ct)
    {
        if (deckCards.Length != deckCards.DistinctBy(dc => new { dc.DeckId, dc.CardId }).Count())
        {
            return null;
        }

        var deckIds = deckCards.Select(dc => dc.DeckId).Distinct().ToArray();
        var cardIds = deckCards.Select(dc => dc.CardId).Distinct().ToArray();

        var dbDeckCards = await _db.DeckCards
            .Where(dc => deckIds.Contains(dc.DeckId) &&
                         cardIds.Contains(dc.CardId))
            .ToArrayAsync(ct);

        var updatesByKey = deckCards.ToDictionary(
            dc => (dc.DeckId, dc.CardId));

        dbDeckCards = dbDeckCards
            .Where(dc => updatesByKey.ContainsKey((dc.DeckId, dc.CardId)))
            .ToArray();

        if (dbDeckCards.Length != updatesByKey.Count)
        {
            return null;
        }

        foreach (var dbDeckCard in dbDeckCards)
        {
            var updated = updatesByKey[(dbDeckCard.DeckId, dbDeckCard.CardId)];

            dbDeckCard.Difficulty = updated.Difficulty;
            dbDeckCard.Position = updated.Position;
        }

        return dbDeckCards;
    }

    public async Task<bool> DeleteDeckCardsAsync(
        Guid deckId,
        Guid[] cardIds,
        CancellationToken ct)
    {
        var distinctCardIds = cardIds.Distinct().ToArray();

        var dbDeckCards = await _db.DeckCards
            .Where(dc => dc.DeckId == deckId && distinctCardIds.Contains(dc.CardId))
            .ToArrayAsync(ct);

        if (dbDeckCards.Length != distinctCardIds.Length)
        {
            return false;
        }

        _db.DeckCards.RemoveRange(dbDeckCards);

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
}