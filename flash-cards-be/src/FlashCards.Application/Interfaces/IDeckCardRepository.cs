using FlashCards.Domain.Entities;

namespace FlashCards.Application.Interfaces;

public interface IDeckCardRepository
{
    Task<DeckCard?> GetDeckCardAsync(Guid deckId, Guid cardId, CancellationToken ct);
    Task<DeckCard[]?> EditDeckCardsAsync(Guid deckId, DeckCard[] deckCards, CancellationToken ct);
    Task<DeckCard[]?> EditDeckCardsAsync(DeckCard[] deckCards, CancellationToken ct);
    Task<DeckCard[]> AddDeckCardsAsync(DeckCard[] deckCards, CancellationToken ct);
    Task<bool> DeleteDeckCardsAsync(Guid deckId, Guid[] cardIds, CancellationToken ct);
    Task<IReadOnlyList<DeckCard>> GetDeckCardsAsync(Guid[] deckIds, Guid[] cardIds, CancellationToken ct);
}