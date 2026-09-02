using FlashCards.Application.Sync.DTOs;
using MediatR;

namespace FlashCards.Application.Sync.Queries.GetFullSync;

public record GetFullSyncQuery() : IRequest<FullSyncDto>;