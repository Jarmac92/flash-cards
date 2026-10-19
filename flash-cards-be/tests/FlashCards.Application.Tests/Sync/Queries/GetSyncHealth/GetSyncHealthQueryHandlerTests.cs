using System.Reflection;
using FlashCards.Application.Interfaces;
using FlashCards.Application.Sync.Queries.GetSyncHealth;
using FlashCards.Domain.Entities;
using Moq;

namespace FlashCards.Application.Tests.Sync.Queries.GetSyncHealth;

public class GetSyncHealthQueryHandlerTests
{
    private readonly Mock<ISyncRepository> _syncRepository = new();

    private GetSyncHealthQueryHandler Handler => new(
        _syncRepository.Object
    );

    [Fact]
    public async Task Returns_Sync_Needed_False_When_Server_Sequence_Equals_Client_Sequence()
    {
        _syncRepository.Setup(x => x.GetLatestSequenceAsync(
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(10);

        var result = await Handler.Handle(
            new GetSyncHealthQuery(10),
            CancellationToken.None);

        _syncRepository.Verify(x => x.GetLatestSequenceAsync(
                It.IsAny<CancellationToken>()),
            Times.Once);

        Assert.False(result.SyncNeeded);
    }

    [Fact]
    public async Task Returns_Sync_Needed_False_When_Server_Sequence_Is_Behind_Client_Sequence()
    {
        _syncRepository.Setup(x => x.GetLatestSequenceAsync(
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(10);

        var result = await Handler.Handle(
            new GetSyncHealthQuery(11),
            CancellationToken.None);

        _syncRepository.Verify(x => x.GetLatestSequenceAsync(
                It.IsAny<CancellationToken>()),
            Times.Once);

        Assert.False(result.SyncNeeded);
    }

    [Fact]
    public async Task Returns_Sync_Needed_True_When_Server_Sequence_Ahead_Of_Client_SequenceAsync()
    {
        _syncRepository.Setup(x => x.GetLatestSequenceAsync(
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(10);

        var result = await Handler.Handle(
            new GetSyncHealthQuery(5),
            CancellationToken.None);

        _syncRepository.Verify(x => x.GetLatestSequenceAsync(
                It.IsAny<CancellationToken>()),
            Times.Once);

        Assert.True(result.SyncNeeded);
        Assert.Equal(10, result.ServerSequence);
    }

    [Fact]
    public async Task Returns_Server_Time()
    {
        _syncRepository.Setup(x => x.GetLatestSequenceAsync(
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(3);

        var result = await Handler.Handle(
            new GetSyncHealthQuery(5),
            CancellationToken.None);

        _syncRepository.Verify(x => x.GetLatestSequenceAsync(
                It.IsAny<CancellationToken>()),
            Times.Once);

        Assert.True(result.ServerTime <= DateTimeOffset.UtcNow);
    }


    [Fact]
    public async Task Returns_Backend_Version()
    {
        _syncRepository.Setup(x => x.GetLatestSequenceAsync(
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(10);

        var expectedVersion = typeof(GetSyncHealthQueryHandler).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        var result = await Handler.Handle(
            new GetSyncHealthQuery(10),
            CancellationToken.None);

        Assert.NotNull(expectedVersion);
        Assert.Equal(expectedVersion, result.Version);
    }

}

