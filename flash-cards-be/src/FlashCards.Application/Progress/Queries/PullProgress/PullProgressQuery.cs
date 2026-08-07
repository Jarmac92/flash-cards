using FlashCards.Domain.Entities;
using MediatR;

namespace FlashCards.Application.Progress.Queries.PullProgress;

public record PullProgressQuery(IReadOnlyCollection<Guid> Ids): IRequest<IReadOnlyList<CardProgress>>;