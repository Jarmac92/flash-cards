using FlashCards.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlashCards.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options) { }

    public DbSet<FlashCard> Cards { get; set; }
    public DbSet<CardBlock> Blocks { get; set; }
    public DbSet<CardProgress> Progress { get; set; }
    public DbSet<DeckCard> DeckCards { get; set; }
    public DbSet<DeckChild> DeckChildren { get; set; }
    public DbSet<Deck> Decks { get; set; }
    public DbSet<SyncChange> SyncChanges { get; set; }
    public DbSet<ImageBlob> Images { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<CardProgress>()
            .HasKey(x => new { x.CardId, x.DeckId, x.DeckListId });

        modelBuilder.Entity<DeckCard>()
            .HasKey(x => new { x.DeckId, x.CardId });

        modelBuilder.Entity<DeckChild>()
            .HasKey(x => new { x.ParentDeckId, x.ChildDeckId });

        modelBuilder.Entity<SyncChange>(entity =>
        {
            entity.HasKey(x => x.Sequence);

            entity.Property(x => x.Sequence)
                .ValueGeneratedOnAdd();
        });
    }
}