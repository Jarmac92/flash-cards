using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlashCards.Infrastructure.Persistence.Repositories;

public class DeckChildRepository : IDeckChildRepository
{
    private readonly AppDbContext _db;

    public DeckChildRepository(
        AppDbContext db
    )
    {
        _db = db;
    }

    public async Task<DeckChild[]> AddDeckChildrenAsync(DeckChild[] deckChildren, CancellationToken ct)
    {
        await _db.DeckChildren.AddRangeAsync(deckChildren, ct);

        return deckChildren;
    }

    public async Task<bool> DeleteDeckChildrenAsync(
        Guid parentDeckId,
        Guid[] childDeckIds,
        CancellationToken ct)
    {
        var distinctChildIds = childDeckIds.Distinct().ToArray();

        var dbDeckChildren = await _db.DeckChildren
            .Where(dc => dc.ParentDeckId == parentDeckId && distinctChildIds.Contains(dc.ChildDeckId))
            .ToArrayAsync(ct);

        if (dbDeckChildren.Length != distinctChildIds.Length)
        {
            return false;
        }

        _db.DeckChildren.RemoveRange(dbDeckChildren);

        return true;
    }

    public async Task<IReadOnlyList<DeckChild>> GetDeckChildrenAsync(Guid parentDeckId, CancellationToken ct)
    {
        return await _db.DeckChildren
            .Where(dc =>
                dc.ParentDeckId == parentDeckId)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<DeckChild>> GetDeckChildrenMultipleAsync(Guid[] deckIds, CancellationToken ct)
    {
        return await _db.DeckChildren
            .Where(dc =>
                deckIds.Length > 0 && deckIds.Contains(dc.ParentDeckId))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<DeckChild>> GetAllDeckChildrenAsync(CancellationToken ct)
    {
        return await _db.DeckChildren.AsNoTracking().ToListAsync(ct);
    }
}