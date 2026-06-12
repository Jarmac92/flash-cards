using FlashCards.Application.Decks.DTOs;
using MediatR;

namespace FlashCards.Application.Decks.Queries.PullDecks;

public record PullDecksQuery(IReadOnlyCollection<Guid> Ids): IRequest<IReadOnlyList<DeckSyncDto>>;