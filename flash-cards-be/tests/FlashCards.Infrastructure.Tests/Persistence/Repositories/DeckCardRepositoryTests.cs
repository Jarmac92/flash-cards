using FlashCards.Domain.Enums;
using FlashCards.Infrastructure.Persistence.Repositories;
using FlashCards.Infrastructure.Tests.Helpers;
using FlashCards.Testing.TestData;
using Microsoft.EntityFrameworkCore;

namespace FlashCards.Infrastructure.Tests.Persistence.Repositories;

public class DeckCardRepositoryTests
{
    [Fact]
    public async Task Should_Add_Deck_Cards()
    {
        await using var factory = new SqliteTestDbFactory();
        var cardId = Guid.NewGuid();

        var deckCards = new[]
        {
            DeckCardFactory.ValidDeckCard(cardId: cardId),
            DeckCardFactory.ValidDeckCard(cardId: cardId)
        };

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckCardRepository(db);

            var result = await repository.AddDeckCardsAsync(deckCards, CancellationToken.None);

            await db.SaveChangesAsync();

            Assert.Equal(deckCards, result);
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var dbDeckCards = await db.DeckCards
                .Where(x => x.CardId == cardId)
                .ToListAsync();

            Assert.Equal(2, dbDeckCards.Count);
            Assert.Contains(dbDeckCards, x => x.DeckId == deckCards[0].DeckId);
            Assert.Contains(dbDeckCards, x => x.DeckId == deckCards[1].DeckId);
        }
    }

    [Fact]
    public async Task Should_Return_Null_If_Any_DeckCard_Not_Found_On_Edit_By_Deck()
    {
        await using var factory = new SqliteTestDbFactory();

        var deckId = Guid.NewGuid();

        var updates = new[]
        {
        DeckCardFactory.ValidDeckCard(deckId: deckId),
        DeckCardFactory.ValidDeckCard(deckId: deckId)
    };

        await using var db = await factory.CreateContextAsync();
        var repository = new DeckCardRepository(db);

        var result = await repository.EditDeckCardsByDeckAsync(
            deckId,
            updates,
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task Should_Set_Values_On_Edit_By_Deck()
    {
        await using var factory = new SqliteTestDbFactory();

        var deckId = Guid.NewGuid();

        var deckCard1 = DeckCardFactory.ValidDeckCard(
            deckId: deckId,
            position: 0,
            difficulty: CardDifficulty.Easy);

        var deckCard2 = DeckCardFactory.ValidDeckCard(
            deckId: deckId,
            position: 1,
            difficulty: CardDifficulty.Easy);

        await using (var db = await factory.CreateContextAsync())
        {
            await db.DeckCards.AddRangeAsync(deckCard1, deckCard2);
            await db.SaveChangesAsync();
        }

        var updates = new[]
        {
            DeckCardFactory.ValidDeckCard(
                deckId: deckId,
                cardId: deckCard1.CardId,
                difficulty: CardDifficulty.Medium,
                position: 10),

            DeckCardFactory.ValidDeckCard(
                deckId: deckId,
                cardId: deckCard2.CardId,
                difficulty: CardDifficulty.Hard,
                position: 20)
        };

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckCardRepository(db);

            var result = await repository.EditDeckCardsByDeckAsync(
                deckId,
                updates,
                CancellationToken.None);

            await db.SaveChangesAsync();

            Assert.NotNull(result);
            Assert.Equal(2, result.Length);
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var dbDeckCards = await db.DeckCards
                .Where(dc => dc.DeckId == deckId)
                .OrderBy(dc => dc.Position)
                .ToArrayAsync();

            Assert.Collection(
                dbDeckCards,
                deckCard =>
                {
                    Assert.Equal(deckCard1.CardId, deckCard.CardId);
                    Assert.Equal(CardDifficulty.Medium, deckCard.Difficulty);
                    Assert.Equal(10, deckCard.Position);
                },
                deckCard =>
                {
                    Assert.Equal(deckCard2.CardId, deckCard.CardId);
                    Assert.Equal(CardDifficulty.Hard, deckCard.Difficulty);
                    Assert.Equal(20, deckCard.Position);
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
            DeckCardFactory.ValidDeckCard(deckId: deckId),
            DeckCardFactory.ValidDeckCard(deckId: Guid.NewGuid())
        };

        await using var db = await factory.CreateContextAsync();
        var repository = new DeckCardRepository(db);

        var result = await repository.EditDeckCardsByDeckAsync(
            deckId,
            updates,
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task Should_Return_Null_If_Any_DeckCard_Not_Found_On_Edit_By_Card()
    {
        await using var factory = new SqliteTestDbFactory();

        var cardId = Guid.NewGuid();

        var updates = new[]
        {
            DeckCardFactory.ValidDeckCard(cardId: cardId),
            DeckCardFactory.ValidDeckCard(cardId: cardId)
        };

        await using var db = await factory.CreateContextAsync();
        var repository = new DeckCardRepository(db);

        var result = await repository.EditDeckCardsByCardAsync(
            cardId,
            updates,
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task Should_Edit_DeckCards_Across_Decks_By_Card()
    {
        await using var factory = new SqliteTestDbFactory();

        var cardId = Guid.NewGuid();

        var deckCard1 = DeckCardFactory.ValidDeckCard(
            cardId: cardId,
            difficulty: CardDifficulty.Easy,
            position: 0);

        var deckCard2 = DeckCardFactory.ValidDeckCard(
            cardId: cardId,
            difficulty: CardDifficulty.Hard,
            position: 1);

        await using (var db = await factory.CreateContextAsync())
        {
            await db.DeckCards.AddRangeAsync(deckCard1, deckCard2);
            await db.SaveChangesAsync();
        }

        var updates = new[]
        {
            DeckCardFactory.ValidDeckCard(
                deckId: deckCard1.DeckId,
                cardId: cardId,
                difficulty: CardDifficulty.Medium,
                position: 10),

            DeckCardFactory.ValidDeckCard(
                deckId: deckCard2.DeckId,
                cardId: cardId,
                difficulty: CardDifficulty.Easy,
                position: 20)
        };

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckCardRepository(db);

            var result = await repository.EditDeckCardsByCardAsync(
                cardId,
                updates,
                CancellationToken.None);

            await db.SaveChangesAsync();

            Assert.NotNull(result);
            Assert.Equal(2, result.Length);
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var dbDeckCard1 = await db.DeckCards.SingleAsync(dc =>
                dc.DeckId == deckCard1.DeckId &&
                dc.CardId == cardId);

            var dbDeckCard2 = await db.DeckCards.SingleAsync(dc =>
                dc.DeckId == deckCard2.DeckId &&
                dc.CardId == cardId);

            Assert.Equal(CardDifficulty.Medium, dbDeckCard1.Difficulty);
            Assert.Equal(10, dbDeckCard1.Position);

            Assert.Equal(CardDifficulty.Easy, dbDeckCard2.Difficulty);
            Assert.Equal(20, dbDeckCard2.Position);
        }
    }

    [Fact]
    public async Task Should_Return_Null_When_Edit_By_Card_Contains_Different_CardId()
    {
        await using var factory = new SqliteTestDbFactory();

        var cardId = Guid.NewGuid();

        var updates = new[]
        {
            DeckCardFactory.ValidDeckCard(cardId: cardId),
            DeckCardFactory.ValidDeckCard(cardId: Guid.NewGuid())
        };

        await using var db = await factory.CreateContextAsync();
        var repository = new DeckCardRepository(db);

        var result = await repository.EditDeckCardsByCardAsync(
            cardId,
            updates,
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task Should_Return_False_If_Any_DeckCard_Not_Found_On_Delete_By_Deck()
    {
        await using var factory = new SqliteTestDbFactory();

        var deckId = Guid.NewGuid();

        var cardIds = new[]
        {
            Guid.NewGuid(),
            Guid.NewGuid()
        };

        await using var db = await factory.CreateContextAsync();
        var repository = new DeckCardRepository(db);

        var result = await repository.DeleteDeckCardsByDeckAsync(
            deckId,
            cardIds,
            CancellationToken.None);

        Assert.False(result);
    }

    [Fact]
    public async Task Should_Remove_DeckCards_On_Delete_By_Deck()
    {
        await using var factory = new SqliteTestDbFactory();

        var deckId = Guid.NewGuid();

        var deckCard1 = DeckCardFactory.ValidDeckCard(deckId: deckId);
        var deckCard2 = DeckCardFactory.ValidDeckCard(deckId: deckId);

        await using (var db = await factory.CreateContextAsync())
        {
            await db.DeckCards.AddRangeAsync(deckCard1, deckCard2);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckCardRepository(db);

            var result = await repository.DeleteDeckCardsByDeckAsync(
                deckId,
                [deckCard1.CardId, deckCard2.CardId],
                CancellationToken.None);

            await db.SaveChangesAsync();

            Assert.True(result);
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var remaining = await db.DeckCards
                .Where(dc => dc.DeckId == deckId)
                .ToArrayAsync();

            Assert.Empty(remaining);
        }
    }

    [Fact]
    public async Task Should_Return_False_If_Any_DeckCard_Not_Found_On_Delete_By_Card()
    {
        await using var factory = new SqliteTestDbFactory();

        var cardId = Guid.NewGuid();

        var deckIds = new[]
        {
            Guid.NewGuid(),
            Guid.NewGuid()
        };

        await using var db = await factory.CreateContextAsync();
        var repository = new DeckCardRepository(db);

        var result = await repository.DeleteDeckCardsByCardAsync(
            cardId,
            deckIds,
            CancellationToken.None);

        Assert.False(result);
    }

    [Fact]
    public async Task Should_Remove_DeckCards_Across_Decks_On_Delete_By_Card()
    {
        await using var factory = new SqliteTestDbFactory();

        var cardId = Guid.NewGuid();

        var deckCard1 = DeckCardFactory.ValidDeckCard(cardId: cardId);
        var deckCard2 = DeckCardFactory.ValidDeckCard(cardId: cardId);

        await using (var db = await factory.CreateContextAsync())
        {
            await db.DeckCards.AddRangeAsync(deckCard1, deckCard2);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckCardRepository(db);

            var result = await repository.DeleteDeckCardsByCardAsync(
                cardId,
                [deckCard1.DeckId, deckCard2.DeckId],
                CancellationToken.None);

            await db.SaveChangesAsync();

            Assert.True(result);
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var remaining = await db.DeckCards
                .Where(dc => dc.CardId == cardId)
                .ToArrayAsync();

            Assert.Empty(remaining);
        }
    }

    [Fact]
    public async Task Should_Only_Delete_DeckCards_From_Specified_Deck()
    {
        await using var factory = new SqliteTestDbFactory();

        var cardId = Guid.NewGuid();
        var targetDeckId = Guid.NewGuid();
        var otherDeckId = Guid.NewGuid();

        var targetDeckCard = DeckCardFactory.ValidDeckCard(
            deckId: targetDeckId,
            cardId: cardId);

        var otherDeckCard = DeckCardFactory.ValidDeckCard(
            deckId: otherDeckId,
            cardId: cardId);

        await using (var db = await factory.CreateContextAsync())
        {
            await db.DeckCards.AddRangeAsync(targetDeckCard, otherDeckCard);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckCardRepository(db);

            var result = await repository.DeleteDeckCardsByDeckAsync(
                targetDeckId,
                [cardId],
                CancellationToken.None);

            await db.SaveChangesAsync();

            Assert.True(result);
        }

        await using (var db = await factory.CreateContextAsync())
        {
            Assert.False(await db.DeckCards.AnyAsync(dc =>
                dc.DeckId == targetDeckId &&
                dc.CardId == cardId));

            Assert.True(await db.DeckCards.AnyAsync(dc =>
                dc.DeckId == otherDeckId &&
                dc.CardId == cardId));
        }
    }

    [Fact]
    public async Task Should_Get_Deck_Cards_By_Deck_Ids()
    {
        await using var factory = new SqliteTestDbFactory();

        var deckId1 = Guid.NewGuid();
        var deckId2 = Guid.NewGuid();

        var deckCard = DeckCardFactory.ValidDeckCard(deckId: deckId1);
        var deckCard2 = DeckCardFactory.ValidDeckCard(deckId: deckId2);
        var deckCard3 = DeckCardFactory.ValidDeckCard();

        await using (var db = await factory.CreateContextAsync())
        {
            await db.DeckCards.AddRangeAsync(deckCard, deckCard2, deckCard3);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckCardRepository(db);

            var dbDeckCards = await repository.GetDeckCardsAsync([deckId1, deckId2], [], CancellationToken.None);

            Assert.Equal(2, dbDeckCards.Count);
            Assert.DoesNotContain(dbDeckCards, x => x.CardId == deckCard3.CardId);
            Assert.Contains(dbDeckCards, x => x.CardId == deckCard.CardId);
            Assert.Contains(dbDeckCards, x => x.CardId == deckCard2.CardId);
        }
    }

    [Fact]
    public async Task Should_Get_Deck_Cards_By_Card_Ids()
    {
        await using var factory = new SqliteTestDbFactory();

        var cardId1 = Guid.NewGuid();
        var cardId2 = Guid.NewGuid();

        var deckCard = DeckCardFactory.ValidDeckCard(cardId: cardId1);
        var deckCard2 = DeckCardFactory.ValidDeckCard();
        var deckCard3 = DeckCardFactory.ValidDeckCard(cardId: cardId2);

        await using (var db = await factory.CreateContextAsync())
        {
            await db.DeckCards.AddRangeAsync(deckCard, deckCard2, deckCard3);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckCardRepository(db);

            var dbDeckCards = await repository.GetDeckCardsAsync([], [cardId1, cardId2], CancellationToken.None);

            Assert.Equal(2, dbDeckCards.Count);
            Assert.DoesNotContain(dbDeckCards, x => x.DeckId == deckCard2.DeckId);
            Assert.Contains(dbDeckCards, x => x.DeckId == deckCard.DeckId);
            Assert.Contains(dbDeckCards, x => x.DeckId == deckCard3.DeckId);
        }
    }

    [Fact]
    public async Task Should_Get_Deck_Cards_By_Both_Deck_Ids_And_Card_Ids()
    {
        await using var factory = new SqliteTestDbFactory();

        var cardId1 = Guid.NewGuid();
        var cardId2 = Guid.NewGuid();
        var deckId = Guid.NewGuid();

        var deckCard = DeckCardFactory.ValidDeckCard(cardId: cardId1);
        var deckCard2 = DeckCardFactory.ValidDeckCard();
        var deckCard3 = DeckCardFactory.ValidDeckCard(cardId: cardId2, deckId: deckId);
        var deckCard4 = DeckCardFactory.ValidDeckCard(deckId: deckId);

        await using (var db = await factory.CreateContextAsync())
        {
            await db.DeckCards.AddRangeAsync(deckCard, deckCard2, deckCard3, deckCard4);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckCardRepository(db);

            var dbDeckCards = await repository.GetDeckCardsAsync([deckId], [cardId1, cardId2], CancellationToken.None);

            Assert.Equal(3, dbDeckCards.Count);
            Assert.DoesNotContain(dbDeckCards, x => x.CardId == deckCard2.CardId);
            Assert.Contains(dbDeckCards, x => x.DeckId == deckCard.DeckId);
            Assert.Contains(dbDeckCards, x => x.CardId == deckCard3.CardId && x.DeckId == deckCard3.DeckId);
            Assert.Contains(dbDeckCards, x => x.CardId == deckCard4.CardId);
        }
    }

    [Fact]
    public async Task Should_Get_All_Deck_Cards()
    {
        await using var factory = new SqliteTestDbFactory();

        var deckCard = DeckCardFactory.ValidDeckCard();
        var deckCard2 = DeckCardFactory.ValidDeckCard();
        var deckCard3 = DeckCardFactory.ValidDeckCard();

        await using (var db = await factory.CreateContextAsync())
        {
            await db.DeckCards.AddRangeAsync(deckCard, deckCard2, deckCard3);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckCardRepository(db);

            var dbDeckCards = await repository.GetAllDeckCardsAsync(CancellationToken.None);

            Assert.Equal(3, dbDeckCards.Count);
            Assert.Contains(dbDeckCards, x => x.CardId == deckCard.CardId);
            Assert.Contains(dbDeckCards, x => x.CardId == deckCard2.CardId);
            Assert.Contains(dbDeckCards, x => x.CardId == deckCard3.CardId);
        }
    }
}