using FlashCards.Application.Common.Services;
using FlashCards.Application.Interfaces;
using FlashCards.Infrastructure.Persistence;
using FlashCards.Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace FlashCards.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services
    )
    {
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ISyncRepository, SyncRepository>();
        services.AddScoped<ICardRepository, CardRepository>();
        services.AddScoped<ICardBlockRepository, CardBlockRepository>();
        services.AddScoped<IDeckCardRepository, DeckCardRepository>();
        services.AddScoped<IDeckRepository, DeckRepository>();
        services.AddScoped<IDeckChildRepository, DeckChildRepository>();
        services.AddScoped<IProgressRepository, ProgressRepository>();
        services.AddScoped<ISyncDataService, SyncDataService>();
        services.AddScoped<ICardUpdateService, CardUpdateService>();
        services.AddScoped<IDeckUpdateService, DeckUpdateService>();

        return services;
    }
}