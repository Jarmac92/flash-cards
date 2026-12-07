using FlashCards.Application.Interfaces;
using FlashCards.Application.Sync.Queries.GetChanges;
using FlashCards.Domain.Entities;
using Moq;

namespace FlashCards.Application.Tests.Sync.Queries.GetChanges;

public class GetChangesQueryHandlerTests
{
    private readonly Mock<ISyncRepository> _syncRepository = new();

    private GetChangesQueryHandler Handler => new(
        _syncRepository.Object
    );

    [Fact]
    public async Task Returns_Changes_When_Client_Sequence_Is_Still_Available()
    {
        var changes = new[]
        {
            new SyncChange { Sequence = 12 },
            new SyncChange { Sequence = 13 }
        };

        _syncRepository.Setup(x => x.CanSyncFromSequenceAsync(
                11,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _syncRepository.Setup(x => x.GetChangesFromSequenceAsync(
                11,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(changes);

        var result = await Handler.Handle(
            new GetChangesQuery(11),
            CancellationToken.None);

        _syncRepository.Verify(x => x.GetChangesFromSequenceAsync(
                11,
                It.IsAny<CancellationToken>()),
            Times.Once);

        Assert.False(result.NeedFullSync);
        Assert.Equal([12, 13], result.Changes.Select(x => x.Sequence));
    }

    [Fact]
    public async Task Returns_FullSync_When_Client_Sequence_Is_Too_Old()
    {
        _syncRepository.Setup(x => x.CanSyncFromSequenceAsync(
                4,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await Handler.Handle(
            new GetChangesQuery(4),
            CancellationToken.None);

        _syncRepository.Verify(x => x.GetChangesFromSequenceAsync(
            It.IsAny<long>(),
            It.IsAny<CancellationToken>()),
        Times.Never);

        Assert.True(result.NeedFullSync);
        Assert.Empty(result.Changes);
    }
}