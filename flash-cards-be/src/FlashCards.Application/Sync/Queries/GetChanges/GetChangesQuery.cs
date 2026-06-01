using FlashCards.Application.Interfaces;
using MediatR;

namespace FlashCards.Application.Sync.Queries.GetChanges;
public record GetChangesQuery(long CurrentSequence): IRequest<GetChangesResponse>, ISequenceQuery;