using FlashCards.Domain.Entities;

namespace FlashCards.Application.Interfaces;

public interface IProgressRepository
{
    Task<CardProgress[]> AddProgressAsync(CardProgress[] progress, CancellationToken ct);
    Task<CardProgress?> EditIndividualCardProgressAsync(CardProgress progress, CancellationToken ct);
    Task<IReadOnlyList<CardProgress>> ResetCardProgressByDeckAsync(Guid deckId, Guid deckListId, DateTimeOffset nextReview, CancellationToken ct);
    Task<CardProgress[]?> EditCardProgressByDeckAsync(Guid deckId, Guid deckListId, CardProgress[] progress, CancellationToken ct);
    Task<bool> DeleteIndividualCardProgressAsync(Guid cardId, Guid deckId, Guid deckListId, CancellationToken ct);
    Task<bool> DeleteCardProgressByCardAsync(Guid cardId, CancellationToken ct);
    Task<bool> DeleteCardProgressByDeckAsync(Guid deckId, CancellationToken ct);
    Task<bool> DeleteCardProgressByDeckListAsync(Guid deckListId, CancellationToken ct);
    Task<CardProgress?> GetIndividualCardProgressAsync(Guid cardId, Guid deckId, Guid deckListId, CancellationToken ct);
    Task<IReadOnlyList<CardProgress>> GetCardProgressAsync(Guid[] cardIds, Guid[] deckIds, Guid[] deckListIds, CancellationToken ct);
}