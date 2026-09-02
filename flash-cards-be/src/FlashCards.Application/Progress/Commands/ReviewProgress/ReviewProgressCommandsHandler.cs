using FlashCards.Application.Interfaces;
using FlashCards.Application.Progress.DTOs;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using MediatR;

namespace FlashCards.Application.Progress.Commands.ReviewProgress;

public class ReviewProgressCommandHandler
    : IRequestHandler<ReviewProgressCommand, ProgressSyncDto>
{
    private readonly IProgressRepository _progressRepository;
    private readonly ISyncRepository _syncRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ReviewProgressCommandHandler(
        IProgressRepository progressRepository,
        ISyncRepository syncRepository,
        IUnitOfWork unitOfWork
    )
    {
        _progressRepository = progressRepository;
        _syncRepository = syncRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<ProgressSyncDto> Handle(ReviewProgressCommand request, CancellationToken ct)
    {
        var review = request.Progress;

        var dbProgress =
        await _progressRepository.EditIndividualCardProgressAsync(review, ct);

        var operation = Operation.Update;

        if (dbProgress is null)
        {
            var addedProgress =
                await _progressRepository.AddProgressAsync([review], ct);

            dbProgress = addedProgress.Single();
            operation = Operation.Create;
        }

        var change = new SyncChange
        {
            EntityId = dbProgress.Id,
            EntityType = EntityType.CardProgress,
            Operation = operation,
            ChangedAt = DateTimeOffset.UtcNow
        };

        await _syncRepository.AddSyncChangeAsync(change, ct);

        await _unitOfWork.SaveChangesAsync(ct);

        return new ProgressSyncDto
        {
            Progresses = [dbProgress],
            Sequence = change.Sequence
        };
    }
}