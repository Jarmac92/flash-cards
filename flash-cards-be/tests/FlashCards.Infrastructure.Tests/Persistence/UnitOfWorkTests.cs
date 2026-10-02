using FlashCards.Application.Common.Exceptions;
using FlashCards.Domain.Entities;
using FlashCards.Infrastructure.Persistence;
using FlashCards.Infrastructure.Persistence.Repositories;
using FlashCards.Infrastructure.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace FlashCards.Infrastructure.Tests.Persistence;

public class UnitOfWorkTests
{
    [Fact]
    public async Task Should_Save_Changes()
    {
        await using var factory = new SqliteTestDbFactory();

        var now = DateTimeOffset.UtcNow;

        await using var db = await factory.CreateContextAsync();

        var unitOfWork = new UnitOfWork(db);

        var card = new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Test Question",
            CreatedAt = now,
            UpdatedAt = now,
            Version = 1
        };

        await db.Cards.AddAsync(card);

        var result = await unitOfWork.SaveChangesAsync(CancellationToken.None);

        Assert.Equal(1, result);
    }

    [Fact]
    public async Task Should_Throw_Concurrency_Exception_On_Concurrency_Conflict()
    {
        await using var factory = new SqliteTestDbFactory();

        var now = DateTimeOffset.UtcNow;
        var cardId = Guid.NewGuid();

        var card = new FlashCard
        {
            Id = cardId,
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
            var unitOfWork = new UnitOfWork(db);

            var staleCard = new FlashCard
            {
                Id = cardId,
                Name = "Updated Question",
                Version = 1
            };

            var result = await repository.EditCardAsync(
                staleCard,
                CancellationToken.None);

            Assert.NotNull(result);

            var exception = await Assert.ThrowsAsync<ConcurrencyException>(
                () => unitOfWork.SaveChangesAsync(CancellationToken.None));

            Assert.IsType<DbUpdateConcurrencyException>(
                exception.InnerException);
        }
    }

    [Fact]
    public async Task Should_Throw_Operation_Canceled_Exception_When_Cancelled()
    {
        await using var factory = new SqliteTestDbFactory();
        await using var db = await factory.CreateContextAsync();

        var card = new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Test Card",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        await db.Cards.AddAsync(card);

        var unitOfWork = new UnitOfWork(db);

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => unitOfWork.SaveChangesAsync(cts.Token));
    }
}