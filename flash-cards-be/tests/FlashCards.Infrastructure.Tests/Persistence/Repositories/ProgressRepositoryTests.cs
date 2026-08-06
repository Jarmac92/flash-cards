using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using FlashCards.Infrastructure.Persistence.Repositories;
using FlashCards.Infrastructure.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace FlashCards.Infrastructure.Tests.Persistence.Repositories;

public class ProgressRepositoryTests
{
    private static CardProgress ValidProgress(
        Guid? cardId = null,
        Guid? deckId = null,
        Guid? deckListId = null,
        DateTimeOffset? lastReviewed = null,
        DateTimeOffset? nextReview = null,
        int? interval = null,
        IntervalUnit? intervalUnit = null,
        int? reviewCount = null
    ) => new()
    {
        CardId = cardId ?? Guid.NewGuid(),
        DeckId = deckId ?? Guid.NewGuid(),
        DeckListId = deckListId ?? Guid.Empty,
        LastReviewed = lastReviewed ?? DateTimeOffset.UtcNow,
        NextReview = nextReview ?? DateTimeOffset.UtcNow.AddDays(1),
        Interval = interval ?? 1,
        IntervalUnit = intervalUnit ?? IntervalUnit.Days,
        ReviewCount = reviewCount ?? 0
    };

    [Fact]
    public async Task Should_Add_Progress()
    {
        await using var factory = new SqliteTestDbFactory();
        var deckId = Guid.NewGuid();

        var progress = new[]
        {
            ValidProgress(deckId: deckId),
            ValidProgress(deckId: deckId)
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

        var progress = ValidProgress();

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
        var progress = ValidProgress();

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
        }
    }

    [Fact]
    public async Task Should_Reset_Values()
    {
        await using var factory = new SqliteTestDbFactory();
        var progress = ValidProgress();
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
    public async Task Should_Return_Null_If_Any_Progress_Not_Found_On_Edit_By_Deck()
    {
        await using var factory = new SqliteTestDbFactory();

        var deckId = Guid.NewGuid();

        var progress = new[]
        {
            ValidProgress(deckId: deckId),
            ValidProgress(deckId: deckId)
        };

        await using var db = await factory.CreateContextAsync();
        var repository = new ProgressRepository(db);

        var result = await repository.EditCardProgressByDeckAsync(
            deckId,
            Guid.Empty,
            progress,
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task Should_Set_Values_On_Edit_By_Deck()
    {
        await using var factory = new SqliteTestDbFactory();

        var deckId = Guid.NewGuid();

        var progress1 = ValidProgress(deckId: deckId);
        var progress2 = ValidProgress(deckId: deckId);

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Progress.AddRangeAsync(progress1,progress2);
            await db.SaveChangesAsync();
        }

        var newDate = DateTimeOffset.UtcNow.AddDays(5);

        progress1.IntervalUnit = IntervalUnit.Minutes;
        progress1.NextReview = newDate;
        progress2.IntervalUnit = IntervalUnit.Hours;
        progress2.ReviewCount = 7;

        var progress = new[]
        {
            progress1,
            progress2
        };

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new ProgressRepository(db);

            var result = await repository.EditCardProgressByDeckAsync(
                deckId,
                Guid.Empty,
                progress,
                CancellationToken.None);

            await db.SaveChangesAsync();

            Assert.NotNull(result);
            Assert.Equal(2, result.Length);
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var dbProgress = await db.Progress
                .Where(p => p.DeckId == deckId)
                .OrderBy(p => p.ReviewCount)
                .ToArrayAsync();

            Assert.Collection(
                dbProgress,
                progress =>
                {
                    Assert.Equal(progress1.DeckId, progress.DeckId);
                    Assert.Equal(progress1.IntervalUnit, progress.IntervalUnit);
                    Assert.Equal(progress1.NextReview, progress.NextReview);
                },
                progress =>
                {
                    Assert.Equal(progress2.DeckId, progress.DeckId);
                    Assert.Equal(progress2.IntervalUnit, progress.IntervalUnit);
                    Assert.Equal(progress2.ReviewCount, progress.ReviewCount);
                });
        }
    }

    [Fact]
    public async Task Should_Return_Null_When_Edit_By_Deck_Contains_Different_DeckId()
    {
        await using var factory = new SqliteTestDbFactory();

        var deckId = Guid.NewGuid();

        var updates = new[]
        {
            ValidProgress(deckId: deckId),
            ValidProgress(deckId: Guid.NewGuid())
        };

        await using var db = await factory.CreateContextAsync();
        var repository = new ProgressRepository(db);

        var result = await repository.EditCardProgressByDeckAsync(
            deckId,
            Guid.Empty,
            updates,
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task Should_Return_False_If_Progress_Not_Found_On_Individual_Delete()
    {
        await using var factory = new SqliteTestDbFactory();

        var progress = ValidProgress();

        await using var db = await factory.CreateContextAsync();
        var repository = new ProgressRepository(db);

        var result = await repository.DeleteIndividualCardProgressAsync(
            progress.CardId,
            progress.DeckId,
            progress.DeckListId,
            CancellationToken.None);

        Assert.False(result);
    }

    [Fact]
    public async Task Should_Remove_Progress_On_Individual_Delete()
    {
        await using var factory = new SqliteTestDbFactory();

        var progress = ValidProgress();

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Progress.AddAsync(progress);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new ProgressRepository(db);

            var result = await repository.DeleteIndividualCardProgressAsync(
                progress.CardId,
                progress.DeckId,
                progress.DeckListId,
                CancellationToken.None);

            await db.SaveChangesAsync();

            Assert.True(result);
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var remaining = await db.Progress
                .Where(dc => dc.DeckId == progress.DeckId)
                .ToArrayAsync();

            Assert.Empty(remaining);
        }
    }

    [Fact]
    public async Task Should_Remove_Progress_By_CardId()
    {
        await using var factory = new SqliteTestDbFactory();

        var cardId = Guid.NewGuid();

        var progress = ValidProgress(cardId: cardId);
        var saveProgress = ValidProgress();

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Progress.AddRangeAsync(progress, saveProgress);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new ProgressRepository(db);

            var result = await repository.DeleteCardProgressByCardAsync(
                cardId,
                CancellationToken.None);

            await db.SaveChangesAsync();

            Assert.True(result);
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var remaining = await db.Progress.ToArrayAsync();

            Assert.Single(remaining);
            Assert.DoesNotContain(remaining, x => x.CardId == progress.CardId);
            Assert.Contains(remaining, x => x.CardId == saveProgress.CardId);
        }
    }

    [Fact]
    public async Task Should_Remove_Progress_By_DeckId()
    {
        await using var factory = new SqliteTestDbFactory();

        var deckId = Guid.NewGuid();

        var progress = ValidProgress(deckId: deckId);
        var saveProgress = ValidProgress();

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Progress.AddRangeAsync(progress, saveProgress);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new ProgressRepository(db);

            var result = await repository.DeleteCardProgressByDeckAsync(
                deckId,
                CancellationToken.None);

            await db.SaveChangesAsync();

            Assert.True(result);
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var remaining = await db.Progress.ToArrayAsync();

            Assert.Single(remaining);
            Assert.DoesNotContain(remaining, x => x.DeckId == progress.DeckId);
            Assert.Contains(remaining, x => x.DeckId == saveProgress.DeckId);
        }
    }

    [Fact]
    public async Task Should_Remove_Progress_By_DeckListId()
    {
        await using var factory = new SqliteTestDbFactory();

        var deckListId = Guid.NewGuid();

        var progress = ValidProgress(deckListId: deckListId);
        var saveProgress = ValidProgress();

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Progress.AddRangeAsync(progress, saveProgress);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new ProgressRepository(db);

            var result = await repository.DeleteCardProgressByDeckListAsync(
                deckListId,
                CancellationToken.None);

            await db.SaveChangesAsync();

            Assert.True(result);
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var remaining = await db.Progress.ToArrayAsync();

            Assert.Single(remaining);
            Assert.DoesNotContain(remaining, x => x.DeckListId == progress.DeckListId);
            Assert.Contains(remaining, x => x.DeckListId == saveProgress.DeckListId);
        }
    }

    [Fact]
    public async Task Should_Get_Individual_Progress()
    {
        await using var factory = new SqliteTestDbFactory();

        var progress1 = ValidProgress();
        var progress2 = ValidProgress();

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Progress.AddRangeAsync(progress1, progress2);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new ProgressRepository(db);

            var result = await repository.GetIndividualCardProgressAsync(progress1.CardId, progress1.DeckId, progress1.DeckListId, CancellationToken.None);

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

        var progress1 = ValidProgress();

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new ProgressRepository(db);

            var result = await repository.GetIndividualCardProgressAsync(progress1.CardId, progress1.DeckId, progress1.DeckListId, CancellationToken.None);

            Assert.Null(result);
        }
    }

    [Fact]
    public async Task Should_Get_Progress_By_Card_Ids()
    {
        await using var factory = new SqliteTestDbFactory();

        var cardId1 = Guid.NewGuid();
        var cardId2 = Guid.NewGuid();

        var progress1 = ValidProgress(cardId: cardId1);
        var progress2 = ValidProgress(cardId: cardId2);
        var progress3 = ValidProgress();

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Progress.AddRangeAsync(progress1, progress2, progress3);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new ProgressRepository(db);

            var dbProgress = await repository.GetCardProgressAsync([cardId1, cardId2], [], [], CancellationToken.None);

            Assert.Equal(2, dbProgress.Count);
            Assert.DoesNotContain(dbProgress, x => x.CardId == progress3.CardId);
            Assert.Contains(dbProgress, x => x.CardId == progress1.CardId);
            Assert.Contains(dbProgress, x => x.CardId == progress2.CardId);
        }
    }

    [Fact]
    public async Task Should_Get_Progress_By_Deck_Ids()
    {
        await using var factory = new SqliteTestDbFactory();

        var deckId1 = Guid.NewGuid();
        var deckId2 = Guid.NewGuid();

        var progress1 = ValidProgress(deckId: deckId1);
        var progress2 = ValidProgress(deckId: deckId2);
        var progress3 = ValidProgress();

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Progress.AddRangeAsync(progress1, progress2, progress3);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new ProgressRepository(db);

            var dbProgress = await repository.GetCardProgressAsync([], [deckId1, deckId2], [], CancellationToken.None);

            Assert.Equal(2, dbProgress.Count);
            Assert.DoesNotContain(dbProgress, x => x.DeckId == progress3.DeckId);
            Assert.Contains(dbProgress, x => x.DeckId == progress1.DeckId);
            Assert.Contains(dbProgress, x => x.DeckId == progress2.DeckId);
        }
    }

    [Fact]
    public async Task Should_Get_Progress_By_DeckList_Ids()
    {
        await using var factory = new SqliteTestDbFactory();

        var deckListId1 = Guid.NewGuid();
        var deckListId2 = Guid.NewGuid();

        var progress1 = ValidProgress(deckListId: deckListId1);
        var progress2 = ValidProgress(deckListId: deckListId2);
        var progress3 = ValidProgress();

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Progress.AddRangeAsync(progress1, progress2, progress3);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new ProgressRepository(db);

            var dbProgress = await repository.GetCardProgressAsync([], [], [deckListId1, deckListId2], CancellationToken.None);

            Assert.Equal(2, dbProgress.Count);
            Assert.DoesNotContain(dbProgress, x => x.DeckListId == progress3.DeckListId);
            Assert.Contains(dbProgress, x => x.DeckListId == progress1.DeckListId);
            Assert.Contains(dbProgress, x => x.DeckListId == progress2.DeckListId);
        }
    }

    [Fact]
    public async Task Should_Get_Progress_By_Deck_And_DeckList_Ids()
    {
        await using var factory = new SqliteTestDbFactory();

        var deckId1 = Guid.NewGuid();
        var deckId2 = Guid.NewGuid();
        var deckListId1 = Guid.NewGuid();

        var progress1 = ValidProgress(deckId: deckId1, deckListId: deckListId1);
        var progress2 = ValidProgress(deckId: deckId2, deckListId: deckListId1);
        var progress3 = ValidProgress();

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Progress.AddRangeAsync(progress1, progress2, progress3);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new ProgressRepository(db);

            var dbProgress = await repository.GetCardProgressAsync([], [deckId1, deckId2], [deckListId1], CancellationToken.None);

            Assert.Equal(2, dbProgress.Count);
            Assert.DoesNotContain(dbProgress, x => x.DeckId == progress3.DeckId);
            Assert.Contains(dbProgress, x => x.DeckId == progress1.DeckId);
            Assert.Contains(dbProgress, x => x.DeckId == progress2.DeckId);
        }
    }
}