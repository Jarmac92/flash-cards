using FlashCards.Application.Cards.DTOs;
using MediatR;

namespace FlashCards.Application.Cards.Queries.PullCards;

public record PullCardsQuery(IReadOnlyCollection<Guid> Ids): IRequest<IReadOnlyList<CardSyncDto>>;