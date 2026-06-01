using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using FlashCards.Infrastructure.Persistence.Repositories;
using FlashCards.Infrastructure.Tests.Helpers;
using FluentAssertions;

namespace FlashCards.Infrastructure.Tests.Persistence.Repositories;

public class SyncRepositoryTests
{
    [Fact]
    public async Task GetLatestSequenceAsync_Should_Return_Zero_When_No_Change_Exists()
    {
        await using var factory = new SqliteTestDbFactory();
        await using var db = await factory.CreateContextAsync();

        var repository = new SyncRepository(db);

        var result = await repository.GetLatestSequenceAsync();

        Assert.Equal(0, result);
    }

    [Fact]
    public async Task GetLatestSequenceAsync_Should_Return_Highest_Sequence_When_Change_Exists()
    {
        await using var factory = new SqliteTestDbFactory();

        await using (var db = await factory.CreateContextAsync())
        {
            db.SyncChanges.AddRange(
                new SyncChange { Sequence = 1, EntityId = Guid.NewGuid(), EntityType = EntityType.Deck, Operation = Operation.Create, ChangedAt = DateTimeOffset.UtcNow },
                new SyncChange { Sequence = 5, EntityId = Guid.NewGuid(), EntityType = EntityType.FlashCard, Operation = Operation.Update, ChangedAt = DateTimeOffset.UtcNow }
            );

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new SyncRepository(db);

            var result = await repository.GetLatestSequenceAsync();

            Assert.Equal(5, result);
        }
    }

    [Fact]
    public async Task GetChangeBySequenceAsync_Returns_Matching_Change()
    {
        await using var factory = new SqliteTestDbFactory();

        var changes = new SyncChange
        {
            Sequence = 1,
            EntityType = EntityType.CardProgress,
            EntityId = Guid.NewGuid(),
            Operation = Operation.Create,
            ChangedAt = DateTimeOffset.UtcNow
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.SyncChanges.AddAsync(changes);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new SyncRepository(db);
            var dbChange = await repository.GetChangeBySequenceAsync(changes.Sequence);
            
            Assert.NotNull(dbChange);

            Assert.Equal(changes.Sequence, dbChange!.Sequence);
            Assert.Equal(changes.EntityId, dbChange.EntityId);
            Assert.Equal(changes.ChangedAt, dbChange.ChangedAt);
        }
    }

    [Fact]
    public async Task GetChangeBySequenceAsync_Returns_Null_No_Matching_Change()
    {
        await using var factory = new SqliteTestDbFactory();

        var changes = new SyncChange
        {
            Sequence = 1,
            EntityType = EntityType.CardProgress,
            EntityId = Guid.NewGuid(),
            Operation = Operation.Create,
            ChangedAt = DateTimeOffset.UtcNow
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.SyncChanges.AddAsync(changes);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new SyncRepository(db);
            var dbChange = await repository.GetChangeBySequenceAsync(17);
            
            Assert.Null(dbChange);
        }
    }

    [Fact]
    public async Task GetChangesFromSequenceAsync_Return_Changes_After_Sequence()
    {
        await using var factory = new SqliteTestDbFactory();

        var changes1 = new SyncChange { Sequence = 5, EntityId = Guid.NewGuid(), EntityType = EntityType.FlashCard, Operation = Operation.Update, ChangedAt = DateTimeOffset.UtcNow };
        var changes2 = new SyncChange { Sequence = 7, EntityId = Guid.NewGuid(), EntityType = EntityType.FlashCard, Operation = Operation.Update, ChangedAt = DateTimeOffset.UtcNow };

        IReadOnlyList<SyncChange> testList = [changes1, changes2];

        await using (var db = await factory.CreateContextAsync())
        {
            db.SyncChanges.AddRange(
                new SyncChange { Sequence = 1, EntityId = Guid.NewGuid(), EntityType = EntityType.Deck, Operation = Operation.Create, ChangedAt = DateTimeOffset.UtcNow },
                changes1,
                changes2
            );

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new SyncRepository(db);

            var result = await repository.GetChangesFromSequenceAsync(1);

            Assert.NotEmpty(result);
            Assert.Equal([5, 7], result.Select(x => x.Sequence));
        }
    }

    [Fact]
    public async Task GetChangesFromSequenceAsync_Returns_Ordered_Changes()
    {
        await using var factory = new SqliteTestDbFactory();

        var changes1 = new SyncChange { Sequence = 5, EntityId = Guid.NewGuid(), EntityType = EntityType.FlashCard, Operation = Operation.Update, ChangedAt = DateTimeOffset.UtcNow };
        var changes2 = new SyncChange { Sequence = 7, EntityId = Guid.NewGuid(), EntityType = EntityType.FlashCard, Operation = Operation.Update, ChangedAt = DateTimeOffset.UtcNow };

        await using (var db = await factory.CreateContextAsync())
        {
            db.SyncChanges.AddRange(
                new SyncChange { Sequence = 1, EntityId = Guid.NewGuid(), EntityType = EntityType.Deck, Operation = Operation.Create, ChangedAt = DateTimeOffset.UtcNow },
                changes2,
                changes1
            );

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new SyncRepository(db);

            var result = await repository.GetChangesFromSequenceAsync(1);

            Assert.NotEmpty(result);
            result.Should().BeInAscendingOrder(item => item.Sequence);
        }
    }

    [Fact]
    public async Task ChangeExistsOnBackened_Returns_True_If_Exists()
    {
        await using var factory = new SqliteTestDbFactory();

        var changes = new SyncChange
        {
            Sequence = 5,
            EntityType = EntityType.CardProgress,
            EntityId = Guid.NewGuid(),
            Operation = Operation.Create,
            ChangedAt = DateTimeOffset.UtcNow
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.SyncChanges.AddAsync(changes);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new SyncRepository(db);
            var dbChange = await repository.CanSyncFromSequenceAsync(4);
            
            Assert.True(dbChange);
        }
    }

    [Fact]
    public async Task ChangeExistsOnBackened_Returns_False_If_Missing()
    {
        await using var factory = new SqliteTestDbFactory();

        var changes = new SyncChange
        {
            Sequence = 5,
            EntityType = EntityType.CardProgress,
            EntityId = Guid.NewGuid(),
            Operation = Operation.Create,
            ChangedAt = DateTimeOffset.UtcNow
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.SyncChanges.AddAsync(changes);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new SyncRepository(db);
            var dbChange = await repository.CanSyncFromSequenceAsync(1);
            
            Assert.False(dbChange);
        }
    }
}