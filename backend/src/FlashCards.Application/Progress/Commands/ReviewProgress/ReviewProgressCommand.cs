using FlashCards.Application.Progress.DTOs;
using FlashCards.Domain.Entities;
using FreeMediator;

namespace FlashCards.Application.Progress.Commands.ReviewProgress;

public record ReviewProgressCommand(CardProgress Progress) : IRequest<ProgressSyncDto>;