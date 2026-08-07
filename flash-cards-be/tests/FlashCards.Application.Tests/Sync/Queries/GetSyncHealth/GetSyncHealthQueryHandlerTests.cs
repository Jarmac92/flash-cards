using FlashCards.Application.Interfaces;
using FlashCards.Application.Sync.Queries.GetSyncHealth;
using FlashCards.Domain.Entities;

namespace FlashCards.Application.Tests.Sync.Queries.GetSyncHealth;

public class GetSyncHealthQueryHandlerTests
{
    [Fact]
    public async Task Returns_Sync_Needed_False_When_Server_Sequence_Equals_Client_Sequence()
    {
        var repo = new FakeSyncRepository
        {
            LatestSequence = 10
        };

        var handler = new GetSyncHealthQueryHandler(repo);

        var result = await handler.Handle(
            new GetSyncHealthQuery(10),
            CancellationToken.None);

        Assert.False(result.SyncNeeded);
    }

    [Fact]
    public async Task Returns_Sync_Needed_False_When_Server_Sequence_Is_Behind_Client_Sequence()
    {
        var repo = new FakeSyncRepository
        {
            LatestSequence = 10
        };

        var handler = new GetSyncHealthQueryHandler(repo);

        var result = await handler.Handle(
            new GetSyncHealthQuery(11),
            CancellationToken.None);

        Assert.False(result.SyncNeeded);
    }

    [Fact]
    public async Task Returns_Sync_Needed_True_When_Server_Sequence_Ahead_Of_Client_SequenceAsync()
    {
        var repo = new FakeSyncRepository
        {
            LatestSequence = 10
        };

        var handler = new GetSyncHealthQueryHandler(repo);

        var result = await handler.Handle(
            new GetSyncHealthQuery(5),
            CancellationToken.None);

        Assert.True(result.SyncNeeded);
        Assert.Equal(10, result.ServerSequence);
    }

    [Fact]
    public async Task Returns_Server_Time()
    {
        var repo = new FakeSyncRepository
        {
            LatestSequence = 3
        };

        var handler = new GetSyncHealthQueryHandler(repo);

        var result = await handler.Handle(
            new GetSyncHealthQuery(5),
            CancellationToken.None);

        Assert.True(result.ServerTime <= DateTimeOffset.UtcNow);
    }

    private class FakeSyncRepository : ISyncRepository
    {
        public long LatestSequence { get; set; }

        public Task<long> GetLatestSequenceAsync(
            CancellationToken ct = default)
        {
            return Task.FromResult(LatestSequence);
        }

        public Task AddSyncChangeAsync(SyncChange change, CancellationToken ct = default)
        {
            throw new NotImplementedException();
        }

        public Task<SyncChange?> GetChangeBySequenceAsync(long sequence, CancellationToken ct = default)
        {
            throw new NotImplementedException();
        }

        public Task<IReadOnlyList<SyncChange>> GetChangesFromSequenceAsync(long fromSequence, CancellationToken ct = default)
        {
            throw new NotImplementedException();
        }

        public Task<bool> CanSyncFromSequenceAsync(long sequence, CancellationToken ct = default)
        {
            throw new NotImplementedException();
        }

        public Task AddSyncChangesAsync(SyncChange[] changes, CancellationToken ct = default)
        {
            throw new NotImplementedException();
        }
    }
}

