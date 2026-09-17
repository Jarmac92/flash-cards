using FlashCards.Application.Cards.DTOs;
using FlashCards.Application.Decks.DTOs;

namespace FlashCards.Application.Interfaces;

public interface ISyncDataService
{
    Task<CardSyncDto?> GetCardSyncAsync(Guid cardId, CancellationToken ct);
    Task<IReadOnlyList<CardSyncDto>> GetCardSyncsAsync(Guid[] cardIds, CancellationToken ct);
    Task<DeckSyncDto?> GetDeckSyncAsync(Guid deckId, CancellationToken ct);
    Task<IReadOnlyList<DeckSyncDto>> GetDeckSyncsAsync(Guid[] deckIds, CancellationToken ct);
}