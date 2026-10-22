using FlashCards.Application.Decks.DTOs;
using FreeMediator;

namespace FlashCards.Application.Decks.Queries.PullDecks;

public record PullDecksQuery(IReadOnlyCollection<Guid> Ids): IRequest<IReadOnlyList<DeckSyncDto>>;