using System.Text.Json.Serialization;
using FlashCards.Application.Cards.Validators;
using FlashCards.Infrastructure;
using FlashCards.Infrastructure.Persistence;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

var dbFileName = builder.Configuration["Database:FileName"]
    ?? throw new InvalidOperationException("Database:FileName is not configured.");

var dataDirectory = Path.GetFullPath(
    Path.Combine(
        builder.Environment.ContentRootPath,
        "..",
        "..",
        "..",
        "data"
    )
);

Directory.CreateDirectory(dataDirectory);

var dbPath = Path.Combine(dataDirectory, dbFileName);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite($"Data Source={dbPath}")
);

builder.Services.AddValidatorsFromAssemblyContaining<PullCardsQueryValidator>();

builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssemblyContaining<GetSyncHealthQueryHandler>();
});

builder.Services.AddInfrastructure();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

app.Run();

