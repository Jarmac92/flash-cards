using FlashCards.Infrastructure.Tests.Helpers;
using Microsoft.Extensions.DependencyInjection;
using FlashCards.Infrastructure.Persistence;
using FlashCards.Application.Cards.Validators;
using Microsoft.EntityFrameworkCore;
using FluentValidation;
using FreeMediator;

namespace FlashCards.Infrastructure.Tests.Persistence;

public class DemoDataSeederTests
{

    [Fact]
    public async Task Should_Seed_Demo_Data_Only_Once()
    {
        await using var factory = new SqliteTestDbFactory();
        var db = await factory.CreateContextAsync();

        var services = new ServiceCollection();

        services.AddLogging();

        services.AddScoped<AppDbContext>(_ => db);

        services.AddValidatorsFromAssemblyContaining<PullCardsQueryValidator>();

        services.AddMediator(cfg =>
        {
            cfg.RegisterServicesFromAssemblyContaining<GetSyncHealthQueryHandler>();
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddInfrastructure();
        services.AddScoped<DemoDataSeeder>();

        await using var provider = services.BuildServiceProvider(
            validateScopes: true);

        await using var scope = provider.CreateAsyncScope();

        var seeder = scope.ServiceProvider
            .GetRequiredService<DemoDataSeeder>();

        await seeder.SeedAsync();

        var initialSequence = await db.SyncChanges
            .MaxAsync(x => x.Sequence);

        var initialSyncCount = await db.SyncChanges.CountAsync();

        await seeder.SeedAsync();

        Assert.Equal(5, await db.Cards.CountAsync());
        Assert.Equal(3, await db.Decks.CountAsync());
        Assert.Equal(10, await db.Blocks.CountAsync());
        Assert.Equal(5, await db.DeckCards.CountAsync());
        Assert.Equal(2, await db.DeckChildren.CountAsync());

        Assert.Equal(
            initialSequence,
            await db.SyncChanges.MaxAsync(x => x.Sequence));

        Assert.Equal(
            initialSyncCount,
            await db.SyncChanges.CountAsync());
        Assert.True(initialSyncCount > 0);
    }

}