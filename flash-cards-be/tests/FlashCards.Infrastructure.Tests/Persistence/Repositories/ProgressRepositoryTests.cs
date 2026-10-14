using FlashCards.Domain.Enums;
using FlashCards.Infrastructure.Persistence.Repositories;
using FlashCards.Infrastructure.Tests.Helpers;
using FlashCards.Testing.TestData;
using Microsoft.EntityFrameworkCore;

namespace FlashCards.Infrastructure.Tests.Persistence.Repositories;

public class ProgressRepositoryTests
{
    [Fact]
    public async Task Should_Add_Progress()
    {
        await using var factory = new SqliteTestDbFactory();
        var deckId = Guid.NewGuid();

        var progress = new[]
        {
            ProgressFactory.ValidProgress(deckId: deckId),
            ProgressFactory.ValidProgress(deckId: deckId)
        };

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new ProgressRepository(db);

            var result = await repository.AddProgressAsync(progress, CancellationToken.None);

            await db.SaveChangesAsync();

            Assert.Equal(progress, result);
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var dbProgress = await db.Progress
                .Where(x => x.DeckId == deckId)
                .ToListAsync();

            Assert.Equal(2, dbProgress.Count);
            Assert.Contains(dbProgress, x => x.DeckId == dbProgress[0].DeckId);
            Assert.Contains(dbProgress, x => x.DeckId == dbProgress[1].DeckId);
        }
    }

    [Fact]
    public async Task Should_Return_Null_If_Not_Found_On_Individual_Edit()
    {
        await using var factory = new SqliteTestDbFactory();

        var progress = ProgressFactory.ValidProgress();

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new ProgressRepository(db);

            var editProgress = await repository.EditIndividualCardProgressAsync(progress, CancellationToken.None);

            Assert.Null(editProgress);
        }
    }

    [Fact]
    public async Task Should_Set_Values_On_Individual_Edit()
    {
        await using var factory = new SqliteTestDbFactory();
        var progress = ProgressFactory.ValidProgress();

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Progress.AddAsync(progress);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new ProgressRepository(db);

            progress.IntervalUnit = IntervalUnit.Minutes;

            await repository.EditIndividualCardProgressAsync(progress, CancellationToken.None);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var editProgress = await db.Progress.FirstOrDefaultAsync(x => x.CardId == progress.CardId);

            Assert.NotNull(editProgress);
            Assert.Equal(IntervalUnit.Minutes, editProgress.IntervalUnit);
            Assert.Equal(2, editProgress.Version);
        }
    }

    [Fact]
    public async Task Should_Throw_Concurrency_Exception_When_Version_Is_Stale()
    {
        await using var factory = new SqliteTestDbFactory();

        var now = DateTimeOffset.UtcNow;
        var progress = ProgressFactory.ValidProgress(version: 2);

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Progress.AddAsync(progress);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new ProgressRepository(db);

            var staleProgress = ProgressFactory.ValidProgress(id: progress.Id, version: 1);

            var result = await repository.EditIndividualCardProgressAsync(
                staleProgress,
                CancellationToken.None);

            Assert.NotNull(result);

            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
                () => db.SaveChangesAsync());
        }
    }

    [Fact]
    public async Task Should_Reset_Values()
    {
        await using var factory = new SqliteTestDbFactory();
        var progress = ProgressFactory.ValidProgress();
        var nextReview = DateTimeOffset.UtcNow.AddDays(5);

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Progress.AddAsync(progress);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new ProgressRepository(db);

            await repository.ResetCardProgressByDeckAsync(progress.DeckId, progress.DeckListId, nextReview, CancellationToken.None);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var editProgress = await db.Progress.FirstOrDefaultAsync(x => x.CardId == progress.CardId);

            Assert.NotNull(editProgress);
            Assert.Null(editProgress.LastReviewed);
            Assert.Equal(nextReview, editProgress.NextReview);
            Assert.Equal(0, editProgress.Interval);
            Assert.Equal(IntervalUnit.Days, editProgress.IntervalUnit);
            Assert.Equal(0, editProgress.ReviewCount);
        }
    }

    [Fact]
    public async Task Should_Get_Individual_Progress()
    {
        await using var factory = new SqliteTestDbFactory();

        var progress1 = ProgressFactory.ValidProgress();
        var progress2 = ProgressFactory.ValidProgress();

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Progress.AddRangeAsync(progress1, progress2);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new ProgressRepository(db);

            var result = await repository.GetIndividualCardProgressAsync(progress1.Id, CancellationToken.None);

            Assert.NotNull(result);
            Assert.Equal(progress1.CardId, result.CardId);
            Assert.Equal(progress1.DeckId, result.DeckId);
            Assert.Equal(progress1.DeckListId, result.DeckListId);
        }
    }

    [Fact]
    public async Task Should_Return_Null_If_Individual_Progress_Not_Found()
    {
        await using var factory = new SqliteTestDbFactory();

        var progress1 = ProgressFactory.ValidProgress();

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new ProgressRepository(db);

            var result = await repository.GetIndividualCardProgressAsync(progress1.Id, CancellationToken.None);

            Assert.Null(result);
        }
    }

    [Fact]
    public async Task Should_Get_Progress_By_Ids()
    {
        await using var factory = new SqliteTestDbFactory();

        var id1 = Guid.NewGuid();
        var id2 = Guid.NewGuid();

        var progress1 = ProgressFactory.ValidProgress(id: id1);
        var progress2 = ProgressFactory.ValidProgress(id: id2);
        var progress3 = ProgressFactory.ValidProgress();

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Progress.AddRangeAsync(progress1, progress2, progress3);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new ProgressRepository(db);

            var dbProgress = await repository.GetCardProgressAsync([id1, id2], CancellationToken.None);

            Assert.Equal(2, dbProgress.Count);
            Assert.DoesNotContain(dbProgress, x => x.Id == progress3.Id);
            Assert.Contains(dbProgress, x => x.Id == progress1.Id);
            Assert.Contains(dbProgress, x => x.Id == progress2.Id);
        }
    }

    [Fact]
    public async Task Should_Get_All_Progress()
    {
        await using var factory = new SqliteTestDbFactory();

        var progress1 = ProgressFactory.ValidProgress();
        var progress2 = ProgressFactory.ValidProgress();
        var progress3 = ProgressFactory.ValidProgress();

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Progress.AddRangeAsync(progress1, progress2, progress3);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new ProgressRepository(db);

            var dbProgress = await repository.GetAllCardProgressAsync(CancellationToken.None);

            Assert.Equal(3, dbProgress.Count);
            Assert.Contains(dbProgress, x => x.Id == progress1.Id);
            Assert.Contains(dbProgress, x => x.Id == progress2.Id);
            Assert.Contains(dbProgress, x => x.Id == progress3.Id);
        }
    }
}