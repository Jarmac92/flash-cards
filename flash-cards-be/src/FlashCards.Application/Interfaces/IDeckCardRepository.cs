using FlashCards.Domain.Entities;

namespace FlashCards.Application.Interfaces;

public interface IDeckCardRepository
{
    Task<DeckCard?> GetDeckCardAsync(Guid deckId, Guid cardId, CancellationToken ct);
    Task<DeckCard?> EditDeckCardAsync(DeckCard deckCard, CancellationToken ct);
    Task<DeckCard[]> AddDeckCardsAsync(DeckCard[] deckCards, CancellationToken ct);
    Task<bool> DeleteDeckCardAsync(Guid deckId, Guid cardId, CancellationToken ct);
    Task<IReadOnlyList<DeckCard>> GetDeckCardsAsync(Guid[] deckIds, Guid[] cardIds, CancellationToken ct);
}