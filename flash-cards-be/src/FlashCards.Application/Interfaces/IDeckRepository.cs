using FlashCards.Domain.Entities;

namespace FlashCards.Application.Interfaces;

public interface IDeckRepository
{
    Task<Deck> AddDeckAsync(Deck deck, CancellationToken ct);
    Task<Deck?> EditDeckAsync(Deck deck, CancellationToken ct);
    Task<Deck?> EditDeckAsync(Guid deckId, CancellationToken ct);
    Task<Deck?> DeleteDeckAsync(Guid id, CancellationToken ct);
    Task<Deck?> GetDeckAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Deck>> GetDecksAsync(Guid[] ids, CancellationToken ct);
}