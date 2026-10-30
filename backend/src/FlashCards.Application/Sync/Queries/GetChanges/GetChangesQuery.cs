using FlashCards.Application.Interfaces;
using FlashCards.Application.Sync.DTOs;
using FreeMediator;

namespace FlashCards.Application.Sync.Queries.GetChanges;
public record GetChangesQuery(long CurrentSequence): IRequest<GetChangesResponse>, ISequenceQuery;