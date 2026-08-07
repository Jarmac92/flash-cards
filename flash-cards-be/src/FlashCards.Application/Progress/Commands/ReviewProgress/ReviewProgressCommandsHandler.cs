using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using MediatR;

namespace FlashCards.Application.Progress.Commands.ReviewProgress;

public class ReviewProgressCommandHandler
    : IRequestHandler<ReviewProgressCommand, CardProgress>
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

    public async Task<CardProgress> Handle(ReviewProgressCommand request, CancellationToken ct)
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

        await _syncRepository.AddSyncChangeAsync(
            new SyncChange
            {
                EntityId = dbProgress.Id,
                EntityType = EntityType.CardProgress,
                Operation = operation,
                ChangedAt = DateTimeOffset.UtcNow
            },
            ct);

        await _unitOfWork.SaveChangesAsync(ct);

        return dbProgress;
    }
}