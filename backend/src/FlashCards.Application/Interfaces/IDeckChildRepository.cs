using FlashCards.Domain.Entities;

namespace FlashCards.Application.Interfaces;

public interface IDeckChildRepository
{
    Task<IReadOnlyList<DeckChild>> GetDeckChildrenAsync(Guid parentDeckId, CancellationToken ct);
    Task<IReadOnlyList<DeckChild>> GetDeckChildrenMultipleAsync(Guid[] deckIds, CancellationToken ct);
    Task<DeckChild[]> AddDeckChildrenAsync(DeckChild[] deckChildren, CancellationToken ct);
    Task<bool> DeleteDeckChildrenAsync(Guid parentDeckId, Guid[] childDeckIds, CancellationToken ct);
    Task<IReadOnlyList<DeckChild>> GetAllDeckChildrenAsync(CancellationToken ct);
}