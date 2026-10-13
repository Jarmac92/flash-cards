using FlashCards.Application.Common.DTOs;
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
        var dbDeck = await _db.Decks.FirstOrDefaultAsync(c => c.Id == deck.Id, ct);

        if (dbDeck is null)
        {
            return null;
        }

        if (dbDeck.DeletedAt is not null)
        {
            return dbDeck;
        }

        _db.Entry(dbDeck).Property(x => x.Version).OriginalValue = deck.Version;

        dbDeck.Name = deck.Name;
        dbDeck.Description = deck.Description;
        dbDeck.UpdatedAt = DateTimeOffset.UtcNow;
        dbDeck.Version++;

        return dbDeck;
    }

    public async Task<(Deck?, bool)> RestoreDeckAsync(Deck deck, CancellationToken ct)
    {
        var dbDeck = await _db.Decks.FirstOrDefaultAsync(c => c.Id == deck.Id, ct);

        if (dbDeck is null)
        {
            return (null, false);
        }

        if (dbDeck.DeletedAt is null)
        {
            return (dbDeck, true);
        }

        _db.Entry(dbDeck).Property(x => x.Version).OriginalValue = deck.Version;

        dbDeck.Name = deck.Name;
        dbDeck.Description = deck.Description;
        dbDeck.DeletedAt = null;
        dbDeck.UpdatedAt = DateTimeOffset.UtcNow;
        dbDeck.Version++;

        return (dbDeck, false);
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

    

    public async Task<IReadOnlyList<Deck>> DeleteDecksAsync(DeleteItem[] items, CancellationToken ct)
    {
        var ids = items.Select(x => x.Id).ToArray();

        var decks = await _db.Decks
            .Where(x => ids.Contains(x.Id) && x.DeletedAt == null)
            .ToListAsync(ct);

        var versions = items.ToDictionary(x => x.Id, x => x.Version);
        var now = DateTimeOffset.UtcNow;

        foreach (var deck in decks)
        {
            var expectedVersion = versions[deck.Id];

            _db.Entry(deck)
                .Property(x => x.Version)
                .OriginalValue = expectedVersion;

            deck.UpdatedAt = now;
            deck.DeletedAt = now;
            deck.Version++;
        }

        return decks;
    }

    public async Task<Deck?> GetDeckAsync(Guid id, CancellationToken ct)
    {
        return await _db.Decks.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task<IReadOnlyList<Deck>> GetDecksAsync(Guid[] ids, CancellationToken ct)
    {
        return await _db.Decks.AsNoTracking().Where(c => ids.Contains(c.Id)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Deck>> GetAllDecksAsync(CancellationToken ct)
    {
        return await _db.Decks.AsNoTracking().Where(d => d.DeletedAt == null).ToListAsync(ct);
    }
}