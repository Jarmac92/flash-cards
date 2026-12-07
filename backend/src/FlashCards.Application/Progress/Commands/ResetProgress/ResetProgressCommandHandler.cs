using FlashCards.Application.Interfaces;
using FlashCards.Application.Progress.DTOs;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using FreeMediator;

namespace FlashCards.Application.Progress.Commands.ResetProgress;

public class ResetProgressCommandHandler
    : IRequestHandler<ResetProgressCommand, ProgressSyncDto>
{
    private readonly IProgressRepository _progressRepository;
    private readonly ISyncRepository _syncRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ResetProgressCommandHandler(
        IProgressRepository progressRepository,
        ISyncRepository syncRepository,
        IUnitOfWork unitOfWork
    )
    {
        _progressRepository = progressRepository;
        _syncRepository = syncRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<ProgressSyncDto> Handle(ResetProgressCommand request, CancellationToken ct)
    {
        var dbProgress = await _progressRepository.ResetCardProgressByDeckAsync(request.DeckId, request.DeckListId, request.NextReview, ct);

        if (dbProgress.Count == 0)
        {
            return new ProgressSyncDto
            {
                Progresses = (CardProgress[])dbProgress,
                Sequence = null
            };
        }

        var changedAt = DateTimeOffset.UtcNow;

        var changes = dbProgress
            .Select(progress => new SyncChange
            {
                EntityId = progress.Id,
                EntityType = EntityType.CardProgress,
                Operation = Operation.Update,
                ChangedAt = changedAt
            })
            .ToArray();

        await _syncRepository.AddSyncChangesAsync([.. changes], ct);

        await _unitOfWork.SaveChangesAsync(ct);

        return new ProgressSyncDto
        {
            Progresses = (CardProgress[])dbProgress,
            Sequence = changes.Max(x => x.Sequence)
        };
    }
}