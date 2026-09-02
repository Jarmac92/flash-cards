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
        var dbCard = await _db.Cards.FirstOrDefaultAsync(c => c.Id == card.Id && c.DeletedAt == null, ct);

        if (dbCard is null)
        {
            return null;
        }

        dbCard.Name = card.Name;
        dbCard.UpdatedAt = DateTimeOffset.UtcNow;

        return dbCard;
    }

    public async Task<IReadOnlyList<FlashCard>> DeleteCardsAsync(Guid[] ids, CancellationToken ct)
    {
        var dbCards = await _db.Cards.Where(c => ids.Contains(c.Id) && c.DeletedAt == null).ToListAsync(ct);

        if (dbCards.Count == 0)
        {
            return [];
        }

        var now = DateTimeOffset.UtcNow;

        foreach(var card in dbCards)
        {
            card.UpdatedAt = now;
            card.DeletedAt = now;
        }

        return dbCards;
    }

    public async Task<FlashCard?> GetCardAsync(Guid id, CancellationToken ct)
    {
        return await _db.Cards.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id && c.DeletedAt == null, ct);
    }

    public async Task<IReadOnlyList<FlashCard>> GetCardsAsync(Guid[] ids, CancellationToken ct)
    {
        return await _db.Cards.AsNoTracking().Where(c => ids.Contains(c.Id) && c.DeletedAt == null).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<FlashCard>> GetAllCardsAsync(CancellationToken ct)
    {
        return await _db.Cards.AsNoTracking().Where(c => c.DeletedAt == null).ToListAsync(ct);
    }
}