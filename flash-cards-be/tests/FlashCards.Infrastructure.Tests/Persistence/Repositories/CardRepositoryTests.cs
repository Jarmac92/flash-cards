using FlashCards.Application.Common.DTOs;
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
            UpdatedAt = now,
            Version = 1
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Cards.AddAsync(card);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new CardRepository(db);

            var editRequest = new FlashCard
            {
                Id = card.Id,
                Name = "New Question",
                Version = 1
            };

            await repository.EditCardAsync(editRequest, CancellationToken.None);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var editCard = await db.Cards.FirstOrDefaultAsync(x => x.Id == card.Id);

            Assert.NotNull(editCard);
            Assert.Equal("New Question", editCard.Name);
            Assert.Equal(2, editCard.Version);
            Assert.True(editCard.UpdatedAt > editCard.CreatedAt);
        }
    }

    [Fact]
    public async Task Should_Return_Null_When_Editing_Deleted_Card()
    {
        await using var factory = new SqliteTestDbFactory();

        var now = DateTimeOffset.UtcNow;
        var card = new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Test Question",
            CreatedAt = now,
            UpdatedAt = now,
            DeletedAt = now,
            Version = 1
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Cards.AddAsync(card);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new CardRepository(db);

            var editRequest = new FlashCard
            {
                Id = card.Id,
                Name = "New Question",
                Version = 1
            };

            var result = await repository.EditCardAsync(
                editRequest,
                CancellationToken.None);

            Assert.Null(result);
        }
    }

    [Fact]
    public async Task Should_Throw_Concurrency_Exception_When_Version_Is_Stale()
    {
        await using var factory = new SqliteTestDbFactory();

        var now = DateTimeOffset.UtcNow;
        var card = new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Test Question",
            CreatedAt = now,
            UpdatedAt = now,
            Version = 2
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Cards.AddAsync(card);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new CardRepository(db);

            var staleCard = new FlashCard
            {
                Id = card.Id,
                Name = "Stale Edit",
                Version = 1
            };

            var result = await repository.EditCardAsync(
                staleCard,
                CancellationToken.None);

            Assert.NotNull(result);

            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
                () => db.SaveChangesAsync());
        }
    }

    [Fact]
    public async Task Should_Return_Null_If_Not_Found_On_Restore()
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
            var repository = new CardRepository(db);

            var restoreCard = await repository.RestoreCardAsync(card, CancellationToken.None);

            Assert.Null(restoreCard);
        }
    }

    [Fact]
    public async Task Should_Return_Null_If_DeletedAt_Null_On_Restore()
    {
        await using var factory = new SqliteTestDbFactory();

        var now = DateTimeOffset.UtcNow;
        var card = new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Test Question",
            CreatedAt = now,
            UpdatedAt = now,
            DeletedAt = null
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Cards.AddAsync(card);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new CardRepository(db);

            var restoreCard = await repository.RestoreCardAsync(card, CancellationToken.None);

            Assert.Null(restoreCard);
        }
    }

    [Fact]
    public async Task Should_Set_Values_On_Restore()
    {
        await using var factory = new SqliteTestDbFactory();
        var now = DateTimeOffset.UtcNow;
        var card = new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Test Question",
            CreatedAt = now,
            UpdatedAt = now,
            DeletedAt = now,
            Version = 1
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Cards.AddAsync(card);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new CardRepository(db);

            var editRequest = new FlashCard
            {
                Id = card.Id,
                Name = "New Question",
                Version = 1
            };

            await repository.RestoreCardAsync(editRequest, CancellationToken.None);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var restoreCard = await db.Cards.FirstOrDefaultAsync(x => x.Id == card.Id);

            Assert.NotNull(restoreCard);
            Assert.Equal("New Question", restoreCard.Name);
            Assert.Equal(2, restoreCard.Version);
            Assert.True(restoreCard.UpdatedAt > restoreCard.CreatedAt);
            Assert.Null(restoreCard.DeletedAt);
        }
    }

    [Fact]
    public async Task Should_Set_Date_And_Update_Version_On_Delete()
    {
        await using var factory = new SqliteTestDbFactory();

        var now = DateTimeOffset.UtcNow;
        var card = new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Test Question",
            CreatedAt = now,
            UpdatedAt = now,
            Version = 1
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Cards.AddAsync(card);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new CardRepository(db);

            var deletedCards = await repository.DeleteCardsAsync(
                [new DeleteItem(card.Id, 1)],
                CancellationToken.None);

            Assert.Single(deletedCards);
            Assert.Equal(card.Id, deletedCards[0].Id);
            Assert.NotNull(deletedCards[0].DeletedAt);
            Assert.Equal(2, deletedCards[0].Version);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var dbCard = await db.Cards.FirstOrDefaultAsync(x => x.Id == card.Id);

            Assert.NotNull(dbCard);
            Assert.NotNull(dbCard.DeletedAt);
            Assert.True(dbCard.DeletedAt <= DateTimeOffset.UtcNow);
            Assert.Equal(dbCard.DeletedAt, dbCard.UpdatedAt);
            Assert.Equal(2, dbCard.Version);
        }
    }

    [Fact]
    public async Task Should_Set_Date_And_Update_Version_On_Delete_For_Multiple_Cards()
    {
        await using var factory = new SqliteTestDbFactory();

        var now = DateTimeOffset.UtcNow;

        var card1 = new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Card 1",
            CreatedAt = now,
            UpdatedAt = now,
            Version = 1
        };

        var card2 = new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Card 2",
            CreatedAt = now,
            UpdatedAt = now,
            Version = 3
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Cards.AddRangeAsync(card1, card2);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new CardRepository(db);

            var deletedCards = await repository.DeleteCardsAsync(
            [
                new DeleteItem(card1.Id, 1),
                new DeleteItem(card2.Id, 3)
            ],
            CancellationToken.None);

            Assert.Equal(2, deletedCards.Count);

            var deletedCard1 = Assert.Single(
            deletedCards,
            x => x.Id == card1.Id);

            var deletedCard2 = Assert.Single(
                deletedCards,
                x => x.Id == card2.Id);

            Assert.NotNull(deletedCard1.DeletedAt);
            Assert.Equal(2, deletedCard1.Version);

            Assert.NotNull(deletedCard2.DeletedAt);
            Assert.Equal(4, deletedCard2.Version);

            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task Should_Return_Empty_If_Not_Found_On_Delete()
    {
        await using var factory = new SqliteTestDbFactory();

        await using var db = await factory.CreateContextAsync();
        var repository = new CardRepository(db);

        var result = await repository.DeleteCardsAsync(
            [new DeleteItem(Guid.NewGuid(), 1)],
            CancellationToken.None);

        Assert.Empty(result);
    }

    [Fact]
    public async Task Should_Return_Empty_If_Card_Is_Already_Deleted()
    {
        await using var factory = new SqliteTestDbFactory();

        var now = DateTimeOffset.UtcNow;

        var card = new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Test Question",
            CreatedAt = now,
            UpdatedAt = now,
            DeletedAt = now,
            Version = 2
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Cards.AddAsync(card);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new CardRepository(db);

            var result = await repository.DeleteCardsAsync(
                [new DeleteItem(card.Id, 2)],
                CancellationToken.None);

            Assert.Empty(result);
        }
    }

    [Fact]
    public async Task Should_Throw_Concurrency_Exception_When_Delete_Version_Is_Stale()
    {
        await using var factory = new SqliteTestDbFactory();

        var now = DateTimeOffset.UtcNow;

        var card = new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Test Question",
            CreatedAt = now,
            UpdatedAt = now,
            Version = 2
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Cards.AddAsync(card);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new CardRepository(db);

            var result = await repository.DeleteCardsAsync(
                [new DeleteItem(card.Id, 1)],
                CancellationToken.None);

            Assert.Single(result);

            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
                () => db.SaveChangesAsync());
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

    [Fact]
    public async Task Should_Get_All_Active_Cards()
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

            var cards = await repository.GetAllCardsAsync(CancellationToken.None);

            Assert.NotEmpty(cards);
            Assert.Equal(2, cards.Count);
            Assert.DoesNotContain(cards, x => x.Id == deletedCard.Id);
            Assert.Contains(cards, x => x.Id == getCard.Id);
            Assert.Contains(cards, x => x.Id == getCard2.Id);
        }
    }
}