using FlashCards.Infrastructure.Tests.Helpers;
using FlashCards.Testing.TestData;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace FlashCards.Infrastructure.Tests.Persistence;

public class AppDbContextTests
{
    [Fact]
    public async Task Should_Create_Database_Schema()
    {
        await using var factory = new SqliteTestDbFactory();
        await using var db = await factory.CreateContextAsync();

        var canConnect = await db.Database.CanConnectAsync();

        Assert.True(canConnect);
    }

    [Fact]
    public async Task Should_Save_And_Load_Flashcard()
    {
        await using var factory = new SqliteTestDbFactory();

        var now = DateTimeOffset.UtcNow;

        var card = CardFactory.ValidCard();

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Cards.AddAsync(card);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var dbCard = await db.Cards.FindAsync(card.Id);

            Assert.NotNull(dbCard);

            Assert.Equal(card.Id, dbCard!.Id);
            Assert.Equal(card.Name, dbCard.Name);
            Assert.Equal(card.CreatedAt, dbCard.CreatedAt);
        }
    }

    [Fact]
    public async Task Should_Persist_Flashcard_Updates()
    {
        await using var factory = new SqliteTestDbFactory();

        var now = DateTimeOffset.UtcNow;

        var card = CardFactory.ValidCard();

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Cards.AddAsync(card);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var dbCard = await db.Cards.FindAsync(card.Id);

            Assert.NotNull(dbCard);

            dbCard!.Name = "update1";
            dbCard.UpdatedAt = DateTimeOffset.UtcNow;

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var dbCard = await db.Cards.FindAsync(card.Id);

            Assert.NotNull(dbCard);

            Assert.Equal("update1", dbCard!.Name);
            Assert.True(dbCard.UpdatedAt > now);
        }
    }

    [Fact]
    public async Task Should_Remove_Flashcard()
    {
        await using var factory = new SqliteTestDbFactory();

        var now = DateTimeOffset.UtcNow;

        var card = CardFactory.ValidCard();

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Cards.AddAsync(card);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var dbCard = await db.Cards.FindAsync(card.Id);

            Assert.NotNull(dbCard);

            db.Cards.Remove(dbCard);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var dbCard = await db.Cards.FindAsync(card.Id);

            Assert.Null(dbCard);
        }
    }

    [Fact]
    public async Task Should_Reject_Duplicates_Composite_Key()
    {
        await using var factory = new SqliteTestDbFactory();

        var now = DateTimeOffset.UtcNow;

        var progress = ProgressFactory.ValidProgress();

        var duplicateProgress = ProgressFactory
            .ValidProgress(cardId: progress.CardId, deckId: progress.DeckId, deckListId: progress.DeckListId);

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Progress.AddAsync(progress);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Progress.AddAsync(duplicateProgress);
            var action = async () => await db.SaveChangesAsync();
            await action.Should().ThrowAsync<DbUpdateException>();
        }
    }
}