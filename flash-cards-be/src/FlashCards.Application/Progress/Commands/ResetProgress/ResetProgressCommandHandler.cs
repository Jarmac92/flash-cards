using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using MediatR;

namespace FlashCards.Application.Progress.Commands.ResetProgress;

public class ResetProgressCommandHandler
    : IRequestHandler<ResetProgressCommand, IReadOnlyList<CardProgress>>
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

    public async Task<IReadOnlyList<CardProgress>> Handle(ResetProgressCommand request, CancellationToken ct)
    {
        var dbProgress = await _progressRepository.ResetCardProgressByDeckAsync(request.DeckId, request.DeckListId, request.NextReview, ct);

        if (dbProgress.Count == 0)
        {
            return dbProgress;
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

        return dbProgress;
    }
}