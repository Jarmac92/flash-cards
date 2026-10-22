using FlashCards.Application.Sync.DTOs;
using FreeMediator;

namespace FlashCards.Application.Sync.Queries.GetFullSync;

public record GetFullSyncQuery() : IRequest<FullSyncDto>;