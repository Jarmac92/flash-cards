using FlashCards.Domain.Entities;
using FreeMediator;

namespace FlashCards.Application.Progress.Queries.PullProgress;

public record PullProgressQuery(IReadOnlyCollection<Guid> Ids): IRequest<IReadOnlyList<CardProgress>>;