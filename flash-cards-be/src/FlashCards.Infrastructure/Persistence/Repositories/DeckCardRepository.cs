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

    public async Task<DeckCard?> EditDeckCardAsync(DeckCard deckCard, CancellationToken ct)
    {
        var dbDeckCard = await _db.DeckCards.FirstOrDefaultAsync(dc => dc.DeckId == deckCard.DeckId && dc.CardId == deckCard.CardId, ct);

        if (dbDeckCard is null)
        {
            return null;
        }

        dbDeckCard.Difficulty = deckCard.Difficulty;
        dbDeckCard.Position = deckCard.Position;

        return dbDeckCard;
    }

    public async Task<bool> DeleteDeckCardAsync(Guid deckId, Guid cardId, CancellationToken ct)
    {
        var deckCard = await _db.DeckCards.FirstOrDefaultAsync(dc => dc.DeckId == deckId && dc.CardId == cardId, ct);

        if (deckCard is null)
        {
            return false;
        }

        _db.DeckCards.Remove(deckCard);

        return true;
    }

    public async Task<DeckCard?> GetDeckCardAsync(Guid deckId, Guid cardId, CancellationToken ct)
    {
        return await _db.DeckCards.Where(dc => dc.CardId == cardId && dc.DeckId == deckId).FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<DeckCard>> GetDeckCardsAsync(Guid[] deckIds, Guid[] cardIds, CancellationToken ct)
    {
        return await _db.DeckCards.Where(dc => deckIds.Contains(dc.DeckId) || cardIds.Contains(dc.CardId)).ToListAsync(ct);
    }
}