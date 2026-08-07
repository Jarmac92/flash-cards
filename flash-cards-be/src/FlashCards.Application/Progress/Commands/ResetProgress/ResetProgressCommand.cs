using FlashCards.Domain.Entities;
using MediatR;

namespace FlashCards.Application.Progress.Commands.ResetProgress;

public record ResetProgressCommand(Guid DeckId, Guid DeckListId, DateTimeOffset NextReview) : IRequest<IReadOnlyList<CardProgress>>;