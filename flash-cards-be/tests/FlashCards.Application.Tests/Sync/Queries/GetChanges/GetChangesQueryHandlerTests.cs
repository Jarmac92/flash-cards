using FlashCards.Application.Interfaces;
using FlashCards.Application.Sync.Queries.GetChanges;
using FlashCards.Domain.Entities;

namespace FlashCards.Application.Tests.Sync.Queries.GetChanges;

public class GetChangesQueryHandlerTests
{
    [Fact]
    public async Task Returns_Changes_When_Client_Sequence_Is_Still_Available()
    {
        var repo = new FakeSyncRepository
        {
            OldestAvailableSequence = 12
        };

        var handler = new GetChangesQueryHandler(repo);

        var result = await handler.Handle(new GetChangesQuery(11), CancellationToken.None);

        Assert.False(result.NeedFullSync);
        Assert.Equal([12, 13], result.Changes.Select(x => x.Sequence));
    }

    [Fact]
    public async Task Returns_FullSync_When_Client_Sequence_Is_Too_Old()
    {
        var repo = new FakeSyncRepository
        {
            OldestAvailableSequence = 12
        };

        var handler = new GetChangesQueryHandler(repo);

        var result = await handler.Handle(new GetChangesQuery(4), CancellationToken.None);

        Assert.True(result.NeedFullSync);
        Assert.Empty(result.Changes);
    }

    private class FakeSyncRepository : ISyncRepository
    {
        public long OldestAvailableSequence { get; set; }

        public Task<long> GetLatestSequenceAsync(
            CancellationToken ct = default)
        {
            throw new NotImplementedException();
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
            IReadOnlyList<SyncChange> changes = [new SyncChange{Sequence = 12}, new SyncChange{Sequence = 13}];
            return Task.FromResult(changes);
        }

        public Task<bool> CanSyncFromSequenceAsync(long sequence, CancellationToken ct = default)
        {
            return Task.FromResult(sequence >= OldestAvailableSequence - 1);
        }

        public Task AddSyncChangesAsync(SyncChange[] changes, CancellationToken ct = default)
        {
            throw new NotImplementedException();
        }
    }
}