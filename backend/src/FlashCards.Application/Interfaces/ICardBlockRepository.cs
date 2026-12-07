using FlashCards.Domain.Entities;

namespace FlashCards.Application.Interfaces;

public interface ICardBlockRepository
{
    Task<CardBlock[]> AddCardBlocksAsync(CardBlock[] blocks, CancellationToken ct);
    Task<CardBlock?> EditCardBlockAsync(CardBlock block, CancellationToken ct);
    Task<IReadOnlyList<CardBlock>> GetCardBlocksByCardAsync(Guid cardId, CancellationToken ct);
    Task<IReadOnlyList<CardBlock>> GetCardBlocksAsync(Guid[] cardIds, CancellationToken ct);
    Task<IReadOnlyList<CardBlock>> GetAllBlocksAsync(CancellationToken ct);
}