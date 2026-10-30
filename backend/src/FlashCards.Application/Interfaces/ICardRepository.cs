using FlashCards.Application.Common.DTOs;
using FlashCards.Domain.Entities;

namespace FlashCards.Application.Interfaces;

public interface ICardRepository
{
    Task<FlashCard> AddCardAsync(FlashCard card, CancellationToken ct);
    Task<FlashCard?> EditCardAsync(FlashCard card, CancellationToken ct);
    Task<IReadOnlyList<FlashCard>> DeleteCardsAsync(DeleteItem[] items, CancellationToken ct);
    Task<FlashCard?> GetCardAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<FlashCard>> GetCardsAsync(Guid[] ids, CancellationToken ct);
    Task<IReadOnlyList<FlashCard>> GetAllCardsAsync(CancellationToken ct);
    Task<(FlashCard?, bool)> RestoreCardAsync(FlashCard card, CancellationToken ct);
}