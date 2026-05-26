using FlashCards.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FlashCards.Infrastructure.Tests.Helpers;

public sealed class SqliteTestDbFactory : IAsyncDisposable
{
    private readonly SqliteConnection _connection;

    public DbContextOptions<AppDbContext> Options { get; }

    public SqliteTestDbFactory()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        Options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;
    }

    public async Task<AppDbContext> CreateContextAsync()
    {
        var db = new AppDbContext(Options);
        await db.Database.EnsureCreatedAsync();
        return db;
    }

    public async ValueTask DisposeAsync()
    {
        await _connection.DisposeAsync();
    }
}