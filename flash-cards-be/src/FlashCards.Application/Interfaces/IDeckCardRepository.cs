using FlashCards.Domain.Entities;

namespace FlashCards.Application.Interfaces;

public interface IDeckCardRepository
{
    Task<DeckCard?> GetDeckCardAsync(Guid deckId, Guid cardId, CancellationToken ct);
    Task<DeckCard[]> AddDeckCardsAsync(DeckCard[] deckCards, CancellationToken ct);
    Task<DeckCard[]?> EditDeckCardsByCardAsync(Guid cardId, DeckCard[] updates, CancellationToken ct);
    Task<DeckCard[]?> EditDeckCardsByDeckAsync(Guid deckId, DeckCard[] updates, CancellationToken ct);
    Task<bool> DeleteDeckCardsByCardAsync(Guid cardId, Guid[] deckIds, CancellationToken ct);
    Task<bool> DeleteDeckCardsByDeckAsync(Guid deckId, Guid[] cardIds, CancellationToken ct);
    Task<IReadOnlyList<DeckCard>> GetDeckCardsAsync(Guid[] deckIds, Guid[] cardIds, CancellationToken ct);
    Task<IReadOnlyList<DeckCard>> GetAllDeckCardsAsync(CancellationToken ct);
}