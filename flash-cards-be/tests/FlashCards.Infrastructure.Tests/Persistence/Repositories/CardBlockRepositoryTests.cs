using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using FlashCards.Infrastructure.Persistence.Repositories;
using FlashCards.Infrastructure.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace FlashCards.Infrastructure.Tests.Persistence.Repositories;

public class CardBlockRepositoryTests
{
    [Fact]
    public async Task Should_Add_Card_Blocks()
    {
        await using var factory = new SqliteTestDbFactory();
        var cardId = Guid.NewGuid();

        var blocks = new[]
        {
            new CardBlock
            {
                Id = Guid.NewGuid(),
                CardId = cardId,
                Side = CardSide.Front,
                Type = CardBlockType.Text,
                TextValue = "Example Question"
            },
            new CardBlock
            {
                Id = Guid.NewGuid(),
                CardId = cardId,
                Side = CardSide.Back,
                Type = CardBlockType.Text,
                TextValue = "Example Answer"
            }
        };

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new CardBlockRepository(db);

            var result = await repository.AddCardBlocksAsync(blocks, CancellationToken.None);

            await db.SaveChangesAsync();

            Assert.Equal(blocks, result);
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var dbBlocks = await db.Blocks
                .Where(x => x.CardId == cardId)
                .ToListAsync();

            Assert.Equal(2, dbBlocks.Count);
            Assert.Contains(dbBlocks, x => x.Id == dbBlocks[0].Id);
            Assert.Contains(dbBlocks, x => x.Id == dbBlocks[1].Id);
        }
    }

    [Fact]
    public async Task Should_Return_Null_If_Not_Found_On_Edit()
    {
        await using var factory = new SqliteTestDbFactory();

        var block = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = Guid.NewGuid(),
            Side = CardSide.Front,
            Type = CardBlockType.Text,
            TextValue = "Example Question"
        };

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new CardBlockRepository(db);

            var editBlock = await repository.EditCardBlockAsync(block, CancellationToken.None);

            Assert.Null(editBlock);
        }
    }

    [Fact]
    public async Task Should_Set_Values_On_Edit()
    {
        await using var factory = new SqliteTestDbFactory();
        var block = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = Guid.NewGuid(),
            Side = CardSide.Front,
            Type = CardBlockType.Text,
            TextValue = "Example Question"
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Blocks.AddAsync(block);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new CardBlockRepository(db);

            block.Side = CardSide.Back;
            block.Type = CardBlockType.Markup;
            block.TextValue = "let solution = example";

            await repository.EditCardBlockAsync(block, CancellationToken.None);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var editBlock = await db.Blocks.Where(x => x.Id == block.Id).FirstOrDefaultAsync();

            Assert.NotNull(editBlock);
            Assert.Equal(CardSide.Back, editBlock.Side);
            Assert.Equal(CardBlockType.Markup, editBlock.Type);
            Assert.Equal("let solution = example", editBlock.TextValue);
            Assert.Null(editBlock.ImageId);
        }
    }

    [Fact]
    public async Task Should_Get_Blocks_For_Multiple_Cards()
    {
        await using var factory = new SqliteTestDbFactory();
        var cardId1 = Guid.NewGuid();
        var cardId2 = Guid.NewGuid();

        var block1 = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = cardId1,
            Side = CardSide.Front,
            Type = CardBlockType.Text,
            TextValue = "Example Question"
        };

        var block2 = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = cardId2,
            Side = CardSide.Front,
            Type = CardBlockType.Text,
            TextValue = "Example Prompt"
        };

        var block3 = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = cardId1,
            Side = CardSide.Back,
            Type = CardBlockType.Text,
            TextValue = "Example Answer"
        };

        var block4 = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = Guid.NewGuid(),
            Side = CardSide.Front,
            Type = CardBlockType.Text,
            TextValue = "Example Clue to Remember"
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Blocks.AddRangeAsync(block1, block2, block3, block4);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new CardBlockRepository(db);

            var blocks = await repository.GetCardBlocksAsync([cardId1, cardId2], CancellationToken.None);

            Assert.Equal(3, blocks.Count);
            Assert.DoesNotContain(blocks, x => x.Id == block4.Id);
            Assert.Contains(blocks, x => x.Id == block1.Id);
            Assert.Contains(blocks, x => x.Id == block2.Id);
            Assert.Contains(blocks, x => x.Id == block3.Id);
        }
    }

    [Fact]
    public async Task Should_Only_Get_Blocks_For_Single_Card()
    {
        await using var factory = new SqliteTestDbFactory();
        var cardId = Guid.NewGuid();

        var block1 = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = Guid.NewGuid(),
            Side = CardSide.Front,
            Type = CardBlockType.Text,
            TextValue = "Example Question"
        };

        var block2 = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = cardId,
            Side = CardSide.Front,
            Type = CardBlockType.Text,
            TextValue = "Example Prompt"
        };

        var block3 = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = cardId,
            Side = CardSide.Front,
            Type = CardBlockType.Text,
            TextValue = "Example Clue to Remember"
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Blocks.AddRangeAsync(block1, block2, block3);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new CardBlockRepository(db);

            var blocks = await repository.GetCardBlocksByCardAsync(cardId, CancellationToken.None);

            Assert.Equal(2, blocks.Count);
            Assert.DoesNotContain(blocks, x => x.Id == block1.Id);
            Assert.Contains(blocks, x => x.Id == block2.Id);
            Assert.Contains(blocks, x => x.Id == block3.Id);
        }
    }

    [Fact]
    public async Task Should_Get_All_Blocks()
    {
        await using var factory = new SqliteTestDbFactory();

        var block1 = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = Guid.NewGuid(),
            Side = CardSide.Front,
            Type = CardBlockType.Text,
            TextValue = "Example Question"
        };

        var block2 = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = Guid.NewGuid(),
            Side = CardSide.Front,
            Type = CardBlockType.Text,
            TextValue = "Example Prompt"
        };

        var block3 = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = Guid.NewGuid(),
            Side = CardSide.Front,
            Type = CardBlockType.Text,
            TextValue = "Example Clue to Remember"
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.Blocks.AddRangeAsync(block1, block2, block3);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new CardBlockRepository(db);

            var blocks = await repository.GetAllBlocksAsync(CancellationToken.None);

            Assert.Equal(3, blocks.Count);
            Assert.Contains(blocks, x => x.Id == block1.Id);
            Assert.Contains(blocks, x => x.Id == block2.Id);
            Assert.Contains(blocks, x => x.Id == block3.Id);
        }
    }
}