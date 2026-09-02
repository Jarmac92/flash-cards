using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlashCards.Infrastructure.Persistence.Repositories;

public class DeckRepository : IDeckRepository
{
    private readonly AppDbContext _db;

    public DeckRepository(
        AppDbContext db
    )
    {
        _db = db;
    }

    public async Task<Deck> AddDeckAsync(Deck deck, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;

        deck.CreatedAt = now;
        deck.UpdatedAt = now;

        await _db.Decks.AddAsync(deck, ct);

        return deck;
    }

    public async Task<Deck?> EditDeckAsync(Deck deck, CancellationToken ct)
    {
        var dbDeck = await _db.Decks.FirstOrDefaultAsync(c => c.Id == deck.Id && c.DeletedAt == null, ct);

        if (dbDeck is null)
        {
            return null;
        }

        dbDeck.Name = deck.Name;
        dbDeck.Description = deck.Description;
        dbDeck.UpdatedAt = DateTimeOffset.UtcNow;

        return dbDeck;
    }

    public async Task<Deck?> EditDeckAsync(Guid deckId, CancellationToken ct)
    {
        var dbDeck = await _db.Decks.FirstOrDefaultAsync(c => c.Id == deckId && c.DeletedAt == null, ct);

        if (dbDeck is null)
        {
            return null;
        }

        dbDeck.UpdatedAt = DateTimeOffset.UtcNow;

        return dbDeck;
    }

    public async Task<IReadOnlyList<Deck>> DeleteDecksAsync(Guid[] ids, CancellationToken ct)
    {
        var dbDecks = await _db.Decks.Where(c => ids.Contains(c.Id) && c.DeletedAt == null).ToListAsync(ct);

        if (dbDecks.Count == 0)
        {
            return [];
        }

        var now = DateTimeOffset.UtcNow;

        foreach(var deck in dbDecks)
        {
            deck.UpdatedAt = now;
            deck.DeletedAt = now;
        }

        return dbDecks;
    }

    public async Task<Deck?> GetDeckAsync(Guid id, CancellationToken ct)
    {
        return await _db.Decks.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id && c.DeletedAt == null, ct);
    }

    public async Task<IReadOnlyList<Deck>> GetDecksAsync(Guid[] ids, CancellationToken ct)
    {
        return await _db.Decks.AsNoTracking().Where(c => ids.Contains(c.Id) && c.DeletedAt == null).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Deck>> GetAllDecksAsync(CancellationToken ct)
    {
        return await _db.Decks.AsNoTracking().Where(d => d.DeletedAt == null).ToListAsync(ct);
    }
}