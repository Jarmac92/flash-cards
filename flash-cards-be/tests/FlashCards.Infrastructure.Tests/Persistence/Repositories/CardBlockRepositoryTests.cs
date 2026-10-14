using FlashCards.Domain.Enums;
using FlashCards.Infrastructure.Persistence.Repositories;
using FlashCards.Infrastructure.Tests.Helpers;
using FlashCards.Testing.TestData;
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
            BlockFactory.ValidBlock(cardId: cardId),
            BlockFactory.ValidBlock(cardId: cardId)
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

        var block = BlockFactory.ValidBlock();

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
        var block = BlockFactory.ValidBlock();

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

        var block1 = BlockFactory.ValidBlock(cardId: cardId1);
        var block2 = BlockFactory.ValidBlock(cardId: cardId2);
        var block3 = BlockFactory.ValidBlock(cardId: cardId1, side: CardSide.Back);
        var block4 = BlockFactory.ValidBlock();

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

        var block1 = BlockFactory.ValidBlock();
        var block2 = BlockFactory.ValidBlock(cardId: cardId);
        var block3 = BlockFactory.ValidBlock(cardId: cardId);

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

        var block1 = BlockFactory.ValidBlock();
        var block2 = BlockFactory.ValidBlock();
        var block3 = BlockFactory.ValidBlock();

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