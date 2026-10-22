using FlashCards.Application.Interfaces;
using FreeMediator;

namespace FlashCards.Application.Sync.Queries.GetChanges;
public record GetChangesQuery(long CurrentSequence): IRequest<GetChangesResponse>, ISequenceQuery;