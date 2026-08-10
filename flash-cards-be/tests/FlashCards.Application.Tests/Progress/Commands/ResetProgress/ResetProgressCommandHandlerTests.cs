
using FlashCards.Application.Interfaces;
using FlashCards.Application.Progress.Commands.ResetProgress;
using FlashCards.Application.Tests.TestData;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using Moq;

namespace FlashCards.Application.Tests.Progress.Commands.ResetProgress;

public class ResetProgressCommandHandlerTests
{
    private readonly Mock<IProgressRepository> _progressRepository = new();
    private readonly Mock<ISyncRepository> _syncRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private ResetProgressCommandHandler Handler => new(
        _progressRepository.Object,
        _syncRepository.Object,
        _unitOfWork.Object);

    [Fact]
    public async Task Should_Reset_Progress_And_Record_Sync_Changes()
    {
        var deckId = Guid.NewGuid();
        var deckListId = Guid.NewGuid();
        var nextReview = DateTimeOffset.UtcNow.AddDays(1);

        CardProgress[] dbProgress =
        [
            ProgressFactory.ValidProgress(),
            ProgressFactory.ValidProgress(),
            ProgressFactory.ValidProgress()
        ];

        _progressRepository
            .Setup(x => x.ResetCardProgressByDeckAsync(
                deckId,
                deckListId,
                nextReview,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbProgress);

        SyncChange[]? capturedChanges = null;

        _syncRepository
            .Setup(x => x.AddSyncChangesAsync(
                It.IsAny<SyncChange[]>(),
                It.IsAny<CancellationToken>()))
            .Callback<SyncChange[], CancellationToken>(
                (changes, _) => capturedChanges = changes)
            .Returns(Task.CompletedTask);

        var command = new ResetProgressCommand(
            deckId,
            deckListId,
            nextReview);

        var result = await Handler.Handle(
            command,
            CancellationToken.None);

        Assert.Same(dbProgress, result.Progresses);

        Assert.NotNull(capturedChanges);
        Assert.Equal(dbProgress.Length, capturedChanges.Length);

        Assert.All(capturedChanges, change =>
        {
            Assert.Equal(EntityType.CardProgress, change.EntityType);
            Assert.Equal(Operation.Update, change.Operation);
        });

        Assert.Equal(
            dbProgress.Select(x => x.Id).Order(),
            capturedChanges.Select(x => x.EntityId).Order());

        Assert.Single(
            capturedChanges
                .Select(x => x.ChangedAt)
                .Distinct());

        _progressRepository.Verify(x =>
            x.ResetCardProgressByDeckAsync(
                deckId,
                deckListId,
                nextReview,
                It.IsAny<CancellationToken>()),
            Times.Once);

        _syncRepository.Verify(x =>
            x.AddSyncChangesAsync(
                It.IsAny<SyncChange[]>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(x =>
            x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Should_Not_Record_Changes_When_No_Progress_Was_Reset()
    {
        var deckId = Guid.NewGuid();
        var deckListId = Guid.NewGuid();
        var nextReview = DateTimeOffset.UtcNow.AddDays(1);

        IReadOnlyList<CardProgress> dbProgress = [];

        _progressRepository
            .Setup(x => x.ResetCardProgressByDeckAsync(
                deckId,
                deckListId,
                nextReview,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbProgress);

        var command = new ResetProgressCommand(
            deckId,
            deckListId,
            nextReview);

        var result = await Handler.Handle(
            command,
            CancellationToken.None);

        Assert.Same(dbProgress, result.Progresses);
        Assert.Empty(result.Progresses);

        _syncRepository.Verify(x =>
            x.AddSyncChangesAsync(
                It.IsAny<SyncChange[]>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(x =>
            x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Should_Not_Save_When_Adding_Sync_Changes_Fails()
    {
        var progress = ProgressFactory.ValidProgress();

        _progressRepository
            .Setup(x => x.ResetCardProgressByDeckAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([progress]);

        _syncRepository
            .Setup(x => x.AddSyncChangesAsync(
                It.IsAny<SyncChange[]>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException());

        var command = new ResetProgressCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Handler.Handle(command, CancellationToken.None));

        _unitOfWork.Verify(x =>
            x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }
}