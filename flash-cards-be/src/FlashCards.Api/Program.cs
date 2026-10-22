using System.Text.Json.Serialization;
using FlashCards.Api.Cards.DTOs;
using FlashCards.Api.Middleware;
using FlashCards.Application.Cards.Validators;
using FlashCards.Infrastructure;
using FlashCards.Infrastructure.Persistence;
using FluentValidation;
using FreeMediator;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

var dbFileName = builder.Configuration["Database:FileName"]
    ?? throw new InvalidOperationException("Database:FileName is not configured.");

var dataDirectory = builder.Configuration["Database:Directory"] ??
    Path.Combine(
        builder.Environment.ContentRootPath,
        "..",
        "..",
        "..",
        "data"
    )
;

dataDirectory = Path.GetFullPath(dataDirectory);

Directory.CreateDirectory(dataDirectory);

var dbPath = Path.Combine(dataDirectory, dbFileName);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite($"Data Source={dbPath}")
);

builder.Services.AddValidatorsFromAssemblyContaining<PullCardsQueryValidator>();

builder.Services.AddMediator(cfg =>
{
    cfg.RegisterServicesFromAssemblyContaining<GetSyncHealthQueryHandler>();
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
});

builder.Services.AddInfrastructure();
builder.Services.AddScoped<DemoDataSeeder>();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (app.Environment.IsEnvironment("Testing"))
{
    app.MapGet("/test-ready", () => Results.Ok());

    app.MapPost("/test-reset", async (
        AppDbContext db,
        CancellationToken ct) =>
    {
        await db.Database.EnsureDeletedAsync(ct);
        await db.Database.MigrateAsync(ct);

        return Results.NoContent();
    });

    app.MapPatch("/test-update-card", async (
        CardRequest request,
        AppDbContext db) =>
    {
        var card = await db.Cards.FindAsync(request.Card.Id);

        if (card is null)
        {
            return Results.NotFound();
        }

        card.Name = request.Card.Name;
        card.Version = request.Card.Version;
        card.UpdatedAt = request.Card.UpdatedAt;
        card.DeletedAt = request.Card.DeletedAt;

        await db.SaveChangesAsync();

        return Results.NoContent();
    });
}

if (!app.Environment.IsEnvironment("Testing"))
{
    app.UseHttpsRedirection();
}

app.UseAuthorization();

app.MapControllers();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    await db.Database.MigrateAsync();

    if (app.Configuration.GetValue<bool>("Database:SeedDemoData"))
    {
        var seeder = scope.ServiceProvider
            .GetRequiredService<DemoDataSeeder>();

        await seeder.SeedAsync();
    }
}

app.Run();

