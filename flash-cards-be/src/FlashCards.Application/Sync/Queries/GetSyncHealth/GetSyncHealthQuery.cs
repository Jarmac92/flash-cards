using FlashCards.Application.Interfaces;
using FreeMediator;

namespace FlashCards.Application.Sync.Queries.GetSyncHealth;
public record GetSyncHealthQuery(long CurrentSequence): IRequest<GetSyncHealthResponse>, ISequenceQuery;