using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlashCards.Infrastructure.Persistence.Repositories;

public class CardBlockRepository : ICardBlockRepository
{
    private readonly AppDbContext _db;

    public CardBlockRepository(
        AppDbContext db
    )
    {
        _db = db;
    }

    public async  Task<CardBlock[]> AddCardBlocksAsync(CardBlock[] blocks, CancellationToken ct)
    {
        await _db.Blocks.AddRangeAsync(blocks, ct);

        return blocks;
    }

    public async Task<CardBlock?> EditCardBlockAsync(CardBlock block, CancellationToken ct)
    {
        var dbBlock = await _db.Blocks.FirstOrDefaultAsync(c => c.Id == block.Id, ct);

        if (dbBlock is null)
        {
            return null;
        }

        dbBlock.Side = block.Side;
        dbBlock.Type = block.Type;
        dbBlock.TextValue = block.TextValue;
        dbBlock.ImageId = block.ImageId;

        return dbBlock;
    }

    public async Task<IReadOnlyList<CardBlock>> GetCardBlocksAsync(Guid[] cardIds, CancellationToken ct)
    {
        return await _db.Blocks.AsNoTracking().Where(cb => cardIds.Contains(cb.CardId)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<CardBlock>> GetCardBlocksByCardAsync(Guid cardId, CancellationToken ct)
    {
        return await _db.Blocks.AsNoTracking().Where(cb => cb.CardId == cardId).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<CardBlock>> GetAllBlocksAsync(CancellationToken ct)
    {
        return await _db.Blocks.AsNoTracking().ToListAsync(ct);
    }
}