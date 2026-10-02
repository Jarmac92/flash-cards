using FlashCards.Domain.Entities;

namespace FlashCards.Application.Interfaces;

public interface ICardUpdateService
{
    Task<CardUpdate?> UpdateCardEntities(Guid cardId, CardBlock[] blocks, DeckCard[] deckCards, CancellationToken ct);
}