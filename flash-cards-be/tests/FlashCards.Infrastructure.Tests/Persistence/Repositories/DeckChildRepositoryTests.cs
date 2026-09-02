using FlashCards.Domain.Entities;
using FlashCards.Infrastructure.Persistence.Repositories;
using FlashCards.Infrastructure.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace FlashCards.Infrastructure.Tests.Persistence.Repositories;

public class DeckChildRepositoryTests
{
    private static DeckChild ValidDeckChild(
        Guid? parentDeckId = null,
        Guid? childDeckId = null
    ) => new()
    {
        ParentDeckId = parentDeckId ?? Guid.NewGuid(),
        ChildDeckId = childDeckId ?? Guid.NewGuid(),
    };

    [Fact]
    public async Task Should_Add_Deck_Children()
    {
        await using var factory = new SqliteTestDbFactory();
        var parentDeckId = Guid.NewGuid();
        var childDeckId = Guid.NewGuid();
        var childDeckId2 = Guid.NewGuid();

        var deckChildren = new[]
        {
            ValidDeckChild(parentDeckId: parentDeckId, childDeckId: childDeckId),
            ValidDeckChild(parentDeckId: parentDeckId, childDeckId: childDeckId2),
        };

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckChildRepository(db);

            var result = await repository.AddDeckChildrenAsync(deckChildren, CancellationToken.None);

            await db.SaveChangesAsync();

            Assert.Equal(deckChildren, result);
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var dbDeckChildren = await db.DeckChildren
                .Where(x => x.ParentDeckId == parentDeckId)
                .ToListAsync();

            Assert.Equal(2, dbDeckChildren.Count);
            Assert.Contains(dbDeckChildren, x => x.ChildDeckId == deckChildren[0].ChildDeckId);
            Assert.Contains(dbDeckChildren, x => x.ChildDeckId == deckChildren[1].ChildDeckId);
        }
    }

    [Fact]
    public async Task Should_Return_False_If_Any_DeckChild_Not_Found_On_Delete()
    {
        await using var factory = new SqliteTestDbFactory();

        var parentDeckId = Guid.NewGuid();
        var childIds = new[] { Guid.NewGuid(), Guid.NewGuid() };

        await using var db = await factory.CreateContextAsync();
        var repository = new DeckChildRepository(db);

        var result = await repository.DeleteDeckChildrenAsync(parentDeckId, childIds, CancellationToken.None);

        Assert.False(result);
    }

    [Fact]
    public async Task Should_Remove_From_Repository_On_Delete()
    {
        await using var factory = new SqliteTestDbFactory();

        var parentDeckId = Guid.NewGuid();
        var childDeckId = Guid.NewGuid();
        var childDeckId2 = Guid.NewGuid();

        var deckChildren = new[]
        {
            ValidDeckChild(parentDeckId: parentDeckId, childDeckId: childDeckId),
            ValidDeckChild(parentDeckId: parentDeckId, childDeckId: childDeckId2),
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.DeckChildren.AddRangeAsync(deckChildren);
            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckChildRepository(db);

            var result = await repository.DeleteDeckChildrenAsync(
                parentDeckId,
                [childDeckId, childDeckId2],
                CancellationToken.None);

            await db.SaveChangesAsync();

            Assert.True(result);
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var remaining = await db.DeckChildren
                .Where(dc => dc.ParentDeckId == parentDeckId)
                .ToArrayAsync();

            Assert.Empty(remaining);
        }
    }

    [Fact]
    public async Task Should_Get_Deck_Children_By_Deck_Ids()
    {
        await using var factory = new SqliteTestDbFactory();

        var parentDeckId = Guid.NewGuid();
        var childDeckId = Guid.NewGuid();
        var childDeckId2 = Guid.NewGuid();

        var differentParentId = Guid.NewGuid();

        var deckChildren = new[]
        {
            ValidDeckChild(parentDeckId: parentDeckId, childDeckId: childDeckId),
            ValidDeckChild(parentDeckId: parentDeckId, childDeckId: childDeckId2),
            ValidDeckChild(parentDeckId: differentParentId, childDeckId: childDeckId)
        };

        await using (var db = await factory.CreateContextAsync())
        {
            await db.DeckChildren.AddRangeAsync(deckChildren);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckChildRepository(db);

            var dbDeckChildren = await repository.GetDeckChildrenAsync(parentDeckId, CancellationToken.None);

            Assert.Equal(2, dbDeckChildren.Count);
            Assert.DoesNotContain(dbDeckChildren, x => x.ParentDeckId == differentParentId);
            Assert.Contains(dbDeckChildren, x => x.ChildDeckId == childDeckId);
            Assert.Contains(dbDeckChildren, x => x.ChildDeckId == childDeckId2);
        }
    }

    [Fact]
    public async Task Should_Get_All_Deck_Children()
    {
        await using var factory = new SqliteTestDbFactory();

        var deckChild1 = ValidDeckChild();
        var deckChild2 = ValidDeckChild();
        var deckChild3 = ValidDeckChild();

        await using (var db = await factory.CreateContextAsync())
        {
            await db.DeckChildren.AddRangeAsync(deckChild1, deckChild2, deckChild3);

            await db.SaveChangesAsync();
        }

        await using (var db = await factory.CreateContextAsync())
        {
            var repository = new DeckChildRepository(db);

            var dbDeckChildren = await repository.GetAllDeckChildrenAsync(CancellationToken.None);

            Assert.Equal(3, dbDeckChildren.Count);
            Assert.Contains(dbDeckChildren, x => x.ChildDeckId == deckChild1.ChildDeckId);
            Assert.Contains(dbDeckChildren, x => x.ChildDeckId == deckChild2.ChildDeckId);
            Assert.Contains(dbDeckChildren, x => x.ChildDeckId == deckChild3.ChildDeckId);
        }
    }
}