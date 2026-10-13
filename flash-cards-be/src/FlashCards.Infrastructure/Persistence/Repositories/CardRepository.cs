using FlashCards.Application.Common.DTOs;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlashCards.Infrastructure.Persistence.Repositories;

public class CardRepository : ICardRepository
{
    private readonly AppDbContext _db;

    public CardRepository(
        AppDbContext db
    )
    {
        _db = db;
    }

    public async Task<FlashCard> AddCardAsync(FlashCard card, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;

        card.CreatedAt = now;
        card.UpdatedAt = now;

        await _db.Cards.AddAsync(card, ct);

        return card;
    }

    public async Task<FlashCard?> EditCardAsync(FlashCard card, CancellationToken ct)
    {
        var dbCard = await _db.Cards
            .FirstOrDefaultAsync(c => c.Id == card.Id, ct
        );

        if (dbCard is null)
        {
            return null;
        }

        if (dbCard.DeletedAt is not null)
        {
            return dbCard;
        }

        _db.Entry(dbCard).Property(x => x.Version).OriginalValue = card.Version;

        dbCard.Name = card.Name;
        dbCard.UpdatedAt = DateTimeOffset.UtcNow;
        dbCard.Version++;

        return dbCard;
    }

    public async Task<(FlashCard?, bool)> RestoreCardAsync(
        FlashCard card,
        CancellationToken ct)
    {
        var dbCard = await _db.Cards
            .FirstOrDefaultAsync(c => c.Id == card.Id, ct);

        if (dbCard is null)
        {
            return (null, false);
        }

        if (dbCard.DeletedAt is null)
        {
            return (dbCard, true);
        }

        _db.Entry(dbCard)
            .Property(x => x.Version)
            .OriginalValue = card.Version;

        dbCard.Name = card.Name;
        dbCard.DeletedAt = null;
        dbCard.UpdatedAt = DateTimeOffset.UtcNow;
        dbCard.Version++;

        return (dbCard, false);
    }

    public async Task<IReadOnlyList<FlashCard>> DeleteCardsAsync(DeleteItem[] items, CancellationToken ct)
    {
        var ids = items.Select(x => x.Id).ToArray();

        var cards = await _db.Cards
            .Where(x => ids.Contains(x.Id) && x.DeletedAt == null)
            .ToListAsync(ct);

        var versions = items.ToDictionary(x => x.Id, x => x.Version);
        var now = DateTimeOffset.UtcNow;

        foreach (var card in cards)
        {
            var expectedVersion = versions[card.Id];

            _db.Entry(card)
                .Property(x => x.Version)
                .OriginalValue = expectedVersion;

            card.UpdatedAt = now;
            card.DeletedAt = now;
            card.Version++;
        }

        return cards;
    }

    public async Task<FlashCard?> GetCardAsync(Guid id, CancellationToken ct)
    {
        return await _db.Cards.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task<IReadOnlyList<FlashCard>> GetCardsAsync(Guid[] ids, CancellationToken ct)
    {
        return await _db.Cards.AsNoTracking().Where(c => ids.Contains(c.Id)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<FlashCard>> GetAllCardsAsync(CancellationToken ct)
    {
        return await _db.Cards.AsNoTracking().Where(c => c.DeletedAt == null).ToListAsync(ct);
    }
}