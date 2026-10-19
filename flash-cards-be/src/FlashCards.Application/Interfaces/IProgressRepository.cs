using FlashCards.Domain.Entities;

namespace FlashCards.Application.Interfaces;

public interface IProgressRepository
{
    Task<CardProgress[]> AddProgressAsync(CardProgress[] progress, CancellationToken ct);
    Task<CardProgress?> EditIndividualCardProgressAsync(CardProgress progress, CancellationToken ct);
    Task<IReadOnlyList<CardProgress>> ResetCardProgressByDeckAsync(Guid deckId, Guid deckListId, DateTimeOffset nextReview, CancellationToken ct);
    Task<CardProgress?> GetIndividualCardProgressAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<CardProgress>> GetCardProgressAsync(Guid[] ids, CancellationToken ct);
    Task<IReadOnlyList<CardProgress>> GetAllCardProgressAsync(CancellationToken ct);
}