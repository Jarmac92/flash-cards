using FlashCards.Application.Progress.DTOs;
using FreeMediator;

namespace FlashCards.Application.Progress.Commands.ResetProgress;

public record ResetProgressCommand(Guid DeckId, Guid DeckListId, DateTimeOffset NextReview) : IRequest<ProgressSyncDto>;