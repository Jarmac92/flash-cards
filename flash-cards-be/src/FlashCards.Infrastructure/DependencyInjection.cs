using FlashCards.Application.Interfaces;
using FlashCards.Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace FlashCards.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services
    )
    {
        services.AddScoped<ISyncRepository, SyncRepository>();

        return services;
    }
}