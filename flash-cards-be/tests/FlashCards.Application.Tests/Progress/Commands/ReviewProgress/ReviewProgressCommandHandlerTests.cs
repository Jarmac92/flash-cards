using FlashCards.Application.Common.Exceptions;
using FlashCards.Application.Interfaces;
using FlashCards.Application.Progress.Commands.ReviewProgress;
using FlashCards.Application.Progress.DTOs;
using FlashCards.Application.Tests.TestData;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using Moq;

namespace FlashCards.Application.Tests.Progress.Commands.ReviewProgress;

public class ReviewProgressCommandHandlerTests
{
    private readonly Mock<IProgressRepository> _progressRepository = new();
    private readonly Mock<ISyncRepository> _syncRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private ReviewProgressCommandHandler Handler => new(
        _progressRepository.Object,
        _syncRepository.Object,
        _unitOfWork.Object);

    [Fact]
    public async Task Should_Update_Existing_Progress_And_Record_Update_Sync_Change()
    {
        var review = ProgressFactory.ValidProgress();
        var dbProgress = ProgressFactory.ValidProgress(id: review.Id);

        _progressRepository
            .Setup(x => x.EditIndividualCardProgressAsync(
                review,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbProgress);

        SyncChange? capturedChange = null;

        _syncRepository
            .Setup(x => x.AddSyncChangeAsync(
                It.IsAny<SyncChange>(),
                It.IsAny<CancellationToken>()))
            .Callback<SyncChange, CancellationToken>(
                (change, _) => capturedChange = change)
            .Returns(Task.CompletedTask);

        var command = new ReviewProgressCommand(review);

        var result = await Handler.Handle(command, CancellationToken.None);

        Assert.Same(dbProgress, result.Progresses[0]);

        Assert.NotNull(capturedChange);
        Assert.Equal(dbProgress.Id, capturedChange.EntityId);
        Assert.Equal(EntityType.CardProgress, capturedChange.EntityType);
        Assert.Equal(Operation.Update, capturedChange.Operation);
        Assert.True(capturedChange.ChangedAt <= DateTimeOffset.UtcNow);

        _progressRepository.Verify(x =>
            x.EditIndividualCardProgressAsync(
                review,
                It.IsAny<CancellationToken>()),
            Times.Once);

        _progressRepository.Verify(x =>
            x.AddProgressAsync(
                It.IsAny<CardProgress[]>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(x =>
            x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Should_Create_Progress_When_Progress_Does_Not_Exist()
    {
        var review = ProgressFactory.ValidProgress();
        var addedProgress = ProgressFactory.ValidProgress();

        _progressRepository
            .Setup(x => x.EditIndividualCardProgressAsync(
                review,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((CardProgress?)null);

        _progressRepository
            .Setup(x => x.AddProgressAsync(
                It.Is<CardProgress[]>(progress =>
                    progress.Length == 1 &&
                    progress[0] == review),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([addedProgress]);

        SyncChange? capturedChange = null;

        _syncRepository
            .Setup(x => x.AddSyncChangeAsync(
                It.IsAny<SyncChange>(),
                It.IsAny<CancellationToken>()))
            .Callback<SyncChange, CancellationToken>(
                (change, _) => capturedChange = change)
            .Returns(Task.CompletedTask);

        var command = new ReviewProgressCommand(review);

        var result = await Handler.Handle(command, CancellationToken.None);

        Assert.Same(addedProgress, result.Progresses[0]);

        Assert.NotNull(capturedChange);
        Assert.Equal(addedProgress.Id, capturedChange.EntityId);
        Assert.Equal(EntityType.CardProgress, capturedChange.EntityType);
        Assert.Equal(Operation.Create, capturedChange.Operation);

        _progressRepository.Verify(x =>
            x.AddProgressAsync(
                It.Is<CardProgress[]>(progress =>
                    progress.Length == 1 &&
                    progress[0] == review),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(x =>
            x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Should_Throw_Conflict_With_Server_Data_When_Card_Progress_Changed()
    {
        var progress = ProgressFactory.ValidProgress();
        var progressSync = new ProgressSyncDto { Progresses = [progress] };

        _progressRepository
            .Setup(x => x.EditIndividualCardProgressAsync(
                progress,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(progress);

        _syncRepository
            .Setup(x => x.AddSyncChangeAsync(
                It.IsAny<SyncChange>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _unitOfWork
            .Setup(x => x.SaveChangesAsync(
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyException());

        _progressRepository
            .Setup(x => x.GetIndividualCardProgressAsync(
                progress.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(progress);

        var command = new ReviewProgressCommand(progress);

        var exception = await Assert.ThrowsAsync<ConflictException<ProgressSyncDto>>(
            () => Handler.Handle(command, CancellationToken.None));

        Assert.Equal(
            "Progress has changed since it was synchronized.",
            exception.Message);

        Assert.Equivalent(progressSync, exception.ServerValue);
    }

    [Fact]
    public async Task Should_Throw_Exception_When_Card_Progress_Was_Deleted()
    {
        var progress = ProgressFactory.ValidProgress();

        _progressRepository
            .Setup(x => x.EditIndividualCardProgressAsync(
                progress,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(progress);

        _syncRepository
            .Setup(x => x.AddSyncChangeAsync(
                It.IsAny<SyncChange>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _unitOfWork
            .Setup(x => x.SaveChangesAsync(
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyException());

        _progressRepository
            .Setup(x => x.GetIndividualCardProgressAsync(
                progress.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((CardProgress?)null);

        var command = new ReviewProgressCommand(progress);

        var exception =
            await Assert.ThrowsAsync<Exception>(
                () => Handler.Handle(command, CancellationToken.None));

        Assert.Equal(
            "Progress was deleted since it was synchronized",
            exception.Message);
    }
}