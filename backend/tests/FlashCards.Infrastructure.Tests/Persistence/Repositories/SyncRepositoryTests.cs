using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using FlashCards.Infrastructure.Persistence.Repositories;
using FlashCards.Infrastructure.Tests.Helpers;
using FlashCards.Testing.TestData;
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
                SyncChangeFactory.ValidChange(),
                SyncChangeFactory.ValidChange(sequence: 5, entityType: EntityType.FlashCard, operation: Operation.Update)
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
    public async Task GetChangesFromSequenceAsync_Return_Changes_After_Sequence()
    {
        await using var factory = new SqliteTestDbFactory();

        var changes1 = SyncChangeFactory.ValidChange(sequence: 5);
        var changes2 = SyncChangeFactory.ValidChange(sequence: 7);

        IReadOnlyList<SyncChange> testList = [changes1, changes2];

        await using (var db = await factory.CreateContextAsync())
        {
            db.SyncChanges.AddRange(
                SyncChangeFactory.ValidChange(),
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

        var changes1 = SyncChangeFactory.ValidChange(sequence: 5);
        var changes2 = SyncChangeFactory.ValidChange(sequence: 7);

        await using (var db = await factory.CreateContextAsync())
        {
            db.SyncChanges.AddRange(
                SyncChangeFactory.ValidChange(),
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
            Assert.Equal(
                result.Select(x => x.Sequence).OrderBy(x => x),
                result.Select(x => x.Sequence)
            );
        }
    }

    [Fact]
    public async Task ChangeExistsOnBackened_Returns_True_If_Exists()
    {
        await using var factory = new SqliteTestDbFactory();

        var changes = SyncChangeFactory.ValidChange(sequence: 5);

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

        var changes = SyncChangeFactory.ValidChange(sequence: 5);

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