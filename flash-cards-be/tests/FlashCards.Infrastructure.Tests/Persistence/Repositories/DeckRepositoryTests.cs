using FlashCards.Domain.Entities;
using FlashCards.Infrastructure.Persistence.Repositories;
using FlashCards.Infrastructure.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace FlashCards.Infrastructure.Tests.Persistence.Repositories;

public class DeckRepositoryTests
{
    private static Deck ValidDeck() => new()
    {
        Id = Guid.NewGuid(),
        Name = "Test Deck",
        Description = "Test Description"
    };

    [Fact]
    public async Task Should_Set_Dates_On_Add()
    {
        await using var factory = new SqliteTestDbFactory();

        var deck = ValidDeck();

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckRepository(db);

            await repository.AddDeckAsync(deck, CancellationToken.None);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var dbDeck = await db.Decks.FirstOrDefaultAsync(d => d.Id == deck.Id);

            Assert.NotNull(dbDeck);
            Assert.Equal(deck.Id, dbDeck.Id);
            Assert.Equal(deck.Name, dbDeck.Name);
            Assert.True(dbDeck.CreatedAt <= DateTimeOffset.UtcNow);
            Assert.Equal(dbDeck.CreatedAt, dbDeck.UpdatedAt);
            Assert.Null(dbDeck.DeletedAt);
        }
    }

    [Fact]
    public async Task Should_Return_Null_If_Not_Found_On_Edit()
    {
        await using var factory = new SqliteTestDbFactory();

        var now = DateTimeOffset.UtcNow;
        var deck = ValidDeck();
        deck.CreatedAt = now;
        deck.UpdatedAt = now;

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckRepository(db);

            var editDeck = await repository.EditDeckAsync(deck, CancellationToken.None);

            Assert.Null(editDeck);
        }
    }

    [Fact]
    public async Task Should_Set_Values_On_Edit()
    {
        await using var factory = new SqliteTestDbFactory();
        var now = DateTimeOffset.UtcNow;
        var deck = ValidDeck();
        deck.CreatedAt = now;
        deck.UpdatedAt = now;

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Decks.AddAsync(deck);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckRepository(db);

            deck.Name = "New Deck";

            await repository.EditDeckAsync(deck, CancellationToken.None);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var editDeck = await db.Decks.FirstOrDefaultAsync(x => x.Id == deck.Id);

            Assert.NotNull(editDeck);
            Assert.Equal("New Deck", editDeck.Name);
            Assert.True(editDeck.UpdatedAt > editDeck.CreatedAt);
        }
    }

    [Fact]
    public async Task Should_Set_Date_On_Edit_By_Id()
    {
        await using var factory = new SqliteTestDbFactory();
        var now = DateTimeOffset.UtcNow;
        var deck = ValidDeck();
        deck.CreatedAt = now;
        deck.UpdatedAt = now;

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Decks.AddAsync(deck);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckRepository(db);

            await repository.EditDeckAsync(deck.Id, CancellationToken.None);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var editDeck = await db.Decks.FirstOrDefaultAsync(x => x.Id == deck.Id);

            Assert.NotNull(editDeck);
            Assert.True(editDeck.UpdatedAt > editDeck.CreatedAt);
        }
    }

    [Fact]
    public async Task Should_Set_Date_On_Delete()
    {
        await using var factory = new SqliteTestDbFactory();

        var now = DateTimeOffset.UtcNow;
        var deck = ValidDeck();
        deck.CreatedAt = now;
        deck.UpdatedAt = now;

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Decks.AddAsync(deck);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckRepository(db);

            var deletedDecks = await repository.DeleteDecksAsync([deck.Id], CancellationToken.None);

            Assert.Single(deletedDecks);
            Assert.Equal(deck.Id, deletedDecks[0].Id);
            Assert.NotNull(deletedDecks[0].DeletedAt);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var dbDeck = await db.Decks.FirstOrDefaultAsync(x => x.Id == deck.Id);

            Assert.NotNull(dbDeck);
            Assert.NotNull(dbDeck.DeletedAt);
            Assert.True(dbDeck.DeletedAt <= DateTimeOffset.UtcNow);
            Assert.Equal(dbDeck.DeletedAt, dbDeck.UpdatedAt);
        }
    }

    [Fact]
    public async Task Should_Set_Date_On_Delete_For_Multiple_Cards()
    {
        await using var factory = new SqliteTestDbFactory();

        var now = DateTimeOffset.UtcNow;

        var deck1 = ValidDeck();
        deck1.CreatedAt = now;
        deck1.UpdatedAt = now;

        var deck2 = ValidDeck();
        deck2.CreatedAt = now;
        deck2.UpdatedAt = now;

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Decks.AddRangeAsync(deck1, deck2);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckRepository(db);

            var deletedDecks = await repository.DeleteDecksAsync(
                [deck1.Id, deck2.Id],
                CancellationToken.None);

            Assert.Equal(2, deletedDecks.Count);
            Assert.All(deletedDecks, deck =>
            {
                Assert.NotNull(deck.DeletedAt);
                Assert.Equal(deck.DeletedAt, deck.UpdatedAt);
            });

            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task Should_Not_Get_Deleted_Deck()
    {
        await using var factory = new SqliteTestDbFactory();

        var now = DateTimeOffset.UtcNow;
        var deck = ValidDeck();
        deck.CreatedAt = now;
        deck.UpdatedAt = now;
        deck.DeletedAt = now;

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Decks.AddAsync(deck);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckRepository(db);

            var dbDeck = await repository.GetDeckAsync(deck.Id, CancellationToken.None);

            Assert.Null(dbDeck);
        }
    }

    [Fact]
    public async Task Should_Return_Empty_If_Not_Found_On_Delete()
    {
        await using var factory = new SqliteTestDbFactory();

        await using var db = await factory.CreateContextAsync();
        var repository = new DeckRepository(db);

        var result = await repository.DeleteDecksAsync([Guid.NewGuid()], CancellationToken.None);

        Assert.Empty(result);
    }

    [Fact]
    public async Task Should_Only_Get_Active_Decks()
    {
        await using var factory = new SqliteTestDbFactory();

        var now = DateTimeOffset.UtcNow;
        var deletedDeck = ValidDeck();
        deletedDeck.CreatedAt = now;
        deletedDeck.UpdatedAt = now;
        deletedDeck.DeletedAt = now;

        var getDeck = ValidDeck();

        var getDeck2 = ValidDeck();

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Decks.AddRangeAsync([deletedDeck, getDeck, getDeck2]);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckRepository(db);

            var decks = await repository.GetDecksAsync([deletedDeck.Id, getDeck.Id, getDeck2.Id], CancellationToken.None);

            Assert.NotEmpty(decks);
            Assert.Equal(2, decks.Count);
            Assert.DoesNotContain(decks, x => x.Id == deletedDeck.Id);
            Assert.Contains(decks, x => x.Id == getDeck.Id);
            Assert.Contains(decks, x => x.Id == getDeck2.Id);
        }
    }

    [Fact]
    public async Task Should_Get_All_Active_Decks()
    {
        await using var factory = new SqliteTestDbFactory();

        var now = DateTimeOffset.UtcNow;
        var deletedDeck = ValidDeck();
        deletedDeck.CreatedAt = now;
        deletedDeck.UpdatedAt = now;
        deletedDeck.DeletedAt = now;

        var getDeck = ValidDeck();

        var getDeck2 = ValidDeck();

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Decks.AddRangeAsync([deletedDeck, getDeck, getDeck2]);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckRepository(db);

            var decks = await repository.GetAllDecksAsync(CancellationToken.None);

            Assert.NotEmpty(decks);
            Assert.Equal(2, decks.Count);
            Assert.DoesNotContain(decks, x => x.Id == deletedDeck.Id);
            Assert.Contains(decks, x => x.Id == getDeck.Id);
            Assert.Contains(decks, x => x.Id == getDeck2.Id);
        }
    }
}