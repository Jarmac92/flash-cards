using FlashCards.Domain.Entities;

namespace FlashCards.Application.Interfaces;

public interface IDeckUpdateService
{
    Task<DeckUpdate?> UpdateDeckEntities(Guid deckId, DeckCard[] deckCards, DeckChild[] deckChildren, CancellationToken ct);
}