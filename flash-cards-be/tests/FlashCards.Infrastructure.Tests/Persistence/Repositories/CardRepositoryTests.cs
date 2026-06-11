using FlashCards.Domain.Entities;
using FlashCards.Infrastructure.Persistence.Repositories;
using FlashCards.Infrastructure.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace FlashCards.Infrastructure.Tests.Persistence.Repositories;

public class CardRepositoryTests
{
    [Fact]
    public async Task Should_Set_Dates_On_Add()
    {
        await using var factory = new SqliteTestDbFactory();

        var card = new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Test Question",
        };

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new CardRepository(db);

            await repository.AddCardAsync(card, CancellationToken.None);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var dbCard = await db.Cards.Where(c => c.Id == card.Id).FirstOrDefaultAsync();

            Assert.NotNull(dbCard);
            Assert.Equal(card.Id, dbCard.Id);
            Assert.Equal(card.Name, dbCard.Name);
            Assert.True(dbCard.CreatedAt <= DateTimeOffset.UtcNow);
            Assert.Equal(dbCard.CreatedAt, dbCard.UpdatedAt);
            Assert.Null(dbCard.DeletedAt);
        }
    }

    [Fact]
    public async Task Should_Return_Null_If_Not_Found_On_Edit()
    {
        await using var factory = new SqliteTestDbFactory();

        var now = DateTimeOffset.UtcNow;
        var card = new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Test Question",
            CreatedAt = now,
            UpdatedAt = now
        };

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new CardRepository(db);

            var editCard = await repository.EditCardAsync(card, CancellationToken.None);

            Assert.Null(editCard);
        }
    }

    [Fact]
    public async Task Should_Set_Values_On_Edit()
    {
        await using var factory = new SqliteTestDbFactory();
        var now = DateTimeOffset.UtcNow;
        var card = new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Test Question",
            CreatedAt = now,
            UpdatedAt = now
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Cards.AddAsync(card);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new CardRepository(db);

            card.Name = "New Question";

            await repository.EditCardAsync(card, CancellationToken.None);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var editCard = await db.Cards.FirstOrDefaultAsync(x => x.Id == card.Id);

            Assert.NotNull(editCard);
            Assert.Equal("New Question", editCard.Name);
            Assert.True(editCard.UpdatedAt > editCard.CreatedAt);
        }
    }

    [Fact]
    public async Task Should_Set_Date_On_Delete()
    {
        await using var factory = new SqliteTestDbFactory();

        var now = DateTimeOffset.UtcNow;
        var card = new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Test Question",
            CreatedAt = now,
            UpdatedAt = now
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Cards.AddAsync(card);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new CardRepository(db);

            var deleteCard = await repository.DeleteCardAsync(card.Id, CancellationToken.None);

            Assert.NotNull(deleteCard);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var dbCard = await db.Cards.FirstOrDefaultAsync(x => x.Id == card.Id);

            Assert.NotNull(dbCard);
            Assert.NotNull(dbCard.DeletedAt);
            Assert.True(dbCard.DeletedAt <= DateTimeOffset.UtcNow);
        }
    }

    [Fact]
    public async Task Should_Not_Get_Deleted_Card()
    {
        await using var factory = new SqliteTestDbFactory();

        var now = DateTimeOffset.UtcNow;
        var card = new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Test Question",
            CreatedAt = now,
            UpdatedAt = now,
            DeletedAt = now
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Cards.AddAsync(card);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new CardRepository(db);

            var dbCard = await repository.GetCardAsync(card.Id, CancellationToken.None);

            Assert.Null(dbCard);
        }
    }

    [Fact]
    public async Task Should_Return_Null_If_Not_Found_On_Delete()
    {
        await using var factory = new SqliteTestDbFactory();

        await using var db = await factory.CreateContextAsync();
        var repository = new CardRepository(db);

        var result = await repository.DeleteCardAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task Should_Only_Get_Active_Cards()
    {
        await using var factory = new SqliteTestDbFactory();

        var now = DateTimeOffset.UtcNow;
        var deletedCard = new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Test Question",
            CreatedAt = now,
            UpdatedAt = now,
            DeletedAt = now
        };

        var getCard = new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Test Question 2",
            CreatedAt = now,
            UpdatedAt = now
        };

        var getCard2 = new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Test Question 3",
            CreatedAt = now,
            UpdatedAt = now
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Cards.AddRangeAsync([deletedCard, getCard, getCard2]);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new CardRepository(db);

            var cards = await repository.GetCardsAsync([deletedCard.Id, getCard.Id, getCard2.Id], CancellationToken.None);

            Assert.NotEmpty(cards);
            Assert.Equal(2, cards.Count);
            Assert.DoesNotContain(cards, x => x.Id == deletedCard.Id);
            Assert.Contains(cards, x => x.Id == getCard.Id);
            Assert.Contains(cards, x => x.Id == getCard2.Id);
        }
    }
}