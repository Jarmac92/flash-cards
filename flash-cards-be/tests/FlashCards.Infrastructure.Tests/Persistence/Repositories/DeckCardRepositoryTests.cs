using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using FlashCards.Infrastructure.Persistence.Repositories;
using FlashCards.Infrastructure.Tests.Helpers;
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
            new DeckCard
            {
                CardId = cardId,
                DeckId = Guid.NewGuid(),
                Difficulty = CardDifficulty.Easy,
                Position = 0
            },
            new DeckCard
            {
                CardId = cardId,
                DeckId = Guid.NewGuid(),
                Difficulty = CardDifficulty.Medium,
                Position = 1
            }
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
    public async Task Should_Return_Null_If_Not_Found_On_Edit()
    {
        await using var factory = new SqliteTestDbFactory();

        var deckCard = new DeckCard
        {
            CardId = Guid.NewGuid(),
            DeckId = Guid.NewGuid(),
            Difficulty = CardDifficulty.Easy,
            Position = 0
        };

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckCardRepository(db);

            var editDeckCard = await repository.EditDeckCardAsync(deckCard, CancellationToken.None);

            Assert.Null(editDeckCard);
        }
    }

    [Fact]
    public async Task Should_Set_Values_On_Edit()
    {
        await using var factory = new SqliteTestDbFactory();

        var deckCard = new DeckCard
        {
            CardId = Guid.NewGuid(),
            DeckId = Guid.NewGuid(),
            Difficulty = CardDifficulty.Easy,
            Position = 0
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.DeckCards.AddAsync(deckCard);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckCardRepository(db);

            deckCard.Difficulty = CardDifficulty.Medium;
            deckCard.Position = 1;

            await repository.EditDeckCardAsync(deckCard, CancellationToken.None);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var editCard = await db.DeckCards.FirstOrDefaultAsync(x => x.CardId == deckCard.CardId);

            Assert.NotNull(editCard);
            Assert.Equal(CardDifficulty.Medium, editCard.Difficulty);
            Assert.Equal(1, editCard.Position);
        }
    }

    [Fact]
    public async Task Should_Return_False_If_Not_Found_On_Delete()
    {
        await using var factory = new SqliteTestDbFactory();

        var deckCard = new DeckCard
        {
            CardId = Guid.NewGuid(),
            DeckId = Guid.NewGuid(),
            Difficulty = CardDifficulty.Easy,
            Position = 0
        };

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckCardRepository(db);

            var deleteDeckCard = await repository.DeleteDeckCardAsync(deckCard.DeckId, deckCard.CardId, CancellationToken.None);

            Assert.False(deleteDeckCard);
        }
    }

    [Fact]
    public async Task Should_Remove_From_Repository_On_Delete()
    {
        await using var factory = new SqliteTestDbFactory();

        var deckCard = new DeckCard
        {
            CardId = Guid.NewGuid(),
            DeckId = Guid.NewGuid(),
            Difficulty = CardDifficulty.Easy,
            Position = 0
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.DeckCards.AddAsync(deckCard);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckCardRepository(db);

            var deleteDeckCard = await repository.DeleteDeckCardAsync(deckCard.DeckId, deckCard.CardId, CancellationToken.None);

            await db.SaveChangesAsync();

            Assert.True(deleteDeckCard);
        }
    }

    [Fact]
    public async Task Should_Get_Deck_Card_By_Deck_And_Card_Id()
    {
        await using var factory = new SqliteTestDbFactory();

        var deckCard = new DeckCard
        {
            CardId = Guid.NewGuid(),
            DeckId = Guid.NewGuid(),
            Difficulty = CardDifficulty.Easy,
            Position = 0
        };

        var deckCard2 = new DeckCard
        {
            CardId = Guid.NewGuid(),
            DeckId = Guid.NewGuid(),
            Difficulty = CardDifficulty.Easy,
            Position = 0
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.DeckCards.AddRangeAsync(deckCard, deckCard2);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckCardRepository(db);

            var dbDeckCard = await repository.GetDeckCardAsync(deckCard.DeckId, deckCard.CardId, CancellationToken.None);

            Assert.NotNull(dbDeckCard);
            Assert.Equal(deckCard.CardId, dbDeckCard.CardId);
            Assert.Equal(deckCard.DeckId, dbDeckCard.DeckId);
        }
    }

    [Fact]
    public async Task Should_Get_Deck_Cards_By_Deck_Ids()
    {
        await using var factory = new SqliteTestDbFactory();

        var deckId1 = Guid.NewGuid();
        var deckId2 = Guid.NewGuid();

        var deckCard = new DeckCard
        {
            CardId = Guid.NewGuid(),
            DeckId = deckId1,
            Difficulty = CardDifficulty.Easy,
            Position = 0
        };

        var deckCard2 = new DeckCard
        {
            CardId = Guid.NewGuid(),
            DeckId = deckId2,
            Difficulty = CardDifficulty.Easy,
            Position = 0
        };

        var deckCard3 = new DeckCard
        {
            CardId = Guid.NewGuid(),
            DeckId = Guid.NewGuid(),
            Difficulty = CardDifficulty.Easy,
            Position = 0
        };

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

        var deckCard = new DeckCard
        {
            CardId = cardId1,
            DeckId = Guid.NewGuid(),
            Difficulty = CardDifficulty.Easy,
            Position = 0
        };

        var deckCard2 = new DeckCard
        {
            CardId = Guid.NewGuid(),
            DeckId = Guid.NewGuid(),
            Difficulty = CardDifficulty.Easy,
            Position = 0
        };

        var deckCard3 = new DeckCard
        {
            CardId = cardId2,
            DeckId = Guid.NewGuid(),
            Difficulty = CardDifficulty.Easy,
            Position = 0
        };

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

        var deckCard = new DeckCard
        {
            CardId = cardId1,
            DeckId = Guid.NewGuid(),
            Difficulty = CardDifficulty.Easy,
            Position = 0
        };

        var deckCard2 = new DeckCard
        {
            CardId = Guid.NewGuid(),
            DeckId = Guid.NewGuid(),
            Difficulty = CardDifficulty.Easy,
            Position = 0
        };

        var deckCard3 = new DeckCard
        {
            CardId = cardId2,
            DeckId = deckId,
            Difficulty = CardDifficulty.Easy,
            Position = 0
        };

        var deckCard4 = new DeckCard
        {
            CardId = Guid.NewGuid(),
            DeckId = deckId,
            Difficulty = CardDifficulty.Hard,
            Position = 1
        };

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
}