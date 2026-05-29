using MediatR;

namespace FlashCards.Application.Sync.Queries.GetSyncHealth;
public record GetSyncHealthQuery(long CurrentSequence): IRequest<GetSyncHealthResponse>;