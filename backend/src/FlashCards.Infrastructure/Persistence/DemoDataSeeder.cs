using FlashCards.Application.Cards.Commands.CreateCard;
using FlashCards.Application.Decks.Commands.CreateDeck;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using FlashCards.Infrastructure.Persistence;
using FreeMediator;
using Microsoft.EntityFrameworkCore;

public sealed class DemoDataSeeder(
    ISender sender,
    AppDbContext db
)
{
    public async Task SeedAsync(
        CancellationToken ct = default
    )
    {
        if (await db.Cards.AnyAsync(ct) || await db.Decks.AnyAsync(ct))
        {
            return;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var deckId1 = Guid.NewGuid();
        var deckId2 = Guid.NewGuid();
        var deckId3 = Guid.NewGuid();

        var now = DateTimeOffset.UtcNow;

        await SeedDecksAsync(deckId1, deckId2, deckId3, now, ct);
        await SeedCardsAsync(deckId1, deckId2, now, ct);

        await transaction.CommitAsync(ct);
    }

    public async Task SeedDecksAsync(
        Guid deckId1,
        Guid deckId2,
        Guid deckId3,
        DateTimeOffset now,
        CancellationToken ct = default
    )
    {
        var deck1 = new Deck
        {
            Id = deckId1,
            Name = "Flash Card Basics",
            Description = "Easy deck to learn the basics.",
            Type = DeckType.Deck,
            CreatedAt = now,
            UpdatedAt = now,
            Version = 1
        };

        var deck2 = new Deck
        {
            Id = deckId2,
            Name = "Flash Card Advanced",
            Description = "Difficult deck to master.",
            Type = DeckType.Deck,
            CreatedAt = now,
            UpdatedAt = now,
            Version = 1
        };

        var deck3 = new Deck
        {
            Id = deckId3,
            Name = "Final Exam Review",
            Description = "Review the basics to the advanced.",
            Type = DeckType.DeckList,
            CreatedAt = now,
            UpdatedAt = now,
            Version = 1
        };

        var deckChild1 = new DeckChild
        {
            ParentDeckId = deckId3,
            ChildDeckId = deckId1
        };

        var deckChild2 = new DeckChild
        {
            ParentDeckId = deckId3,
            ChildDeckId = deckId2
        };

        await sender.Send(new CreateDeckCommand(deck1, [], []), ct);
        await sender.Send(new CreateDeckCommand(deck2, [], []), ct);
        await sender.Send(new CreateDeckCommand(deck3, [], [deckChild1, deckChild2]), ct);
    }

    public async Task SeedCardsAsync(
        Guid deckId1,
        Guid deckId2,
        DateTimeOffset now,
        CancellationToken ct = default
    )
    {
        var card1 = new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Basic Question 1",
            CreatedAt = now,
            UpdatedAt = now,
            Version = 1
        };

        var card2 = new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Basic Question 2",
            CreatedAt = now,
            UpdatedAt = now,
            Version = 1
        };

        var card3 = new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Basic Question 3",
            CreatedAt = now,
            UpdatedAt = now,
            Version = 1
        };

        var card4 = new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Advanced Question 1",
            CreatedAt = now,
            UpdatedAt = now,
            Version = 1
        };

        var card5 = new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Advanced Question 2",
            CreatedAt = now,
            UpdatedAt = now,
            Version = 1
        };

        var block1F = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = card1.Id,
            Side = CardSide.Front,
            Type = CardBlockType.Text,
            TextValue = "What is a card block?"
        };

        var block1B = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = card1.Id,
            Side = CardSide.Back,
            Type = CardBlockType.Text,
            TextValue = "The front or back of a flash card."
        };

        var block2F = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = card2.Id,
            Side = CardSide.Front,
            Type = CardBlockType.Text,
            TextValue = "Where do I review the cards?"
        };

        var block2B = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = card2.Id,
            Side = CardSide.Back,
            Type = CardBlockType.Text,
            TextValue = "The study page."
        };

        var block3F = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = card3.Id,
            Side = CardSide.Front,
            Type = CardBlockType.Text,
            TextValue = "Why do I need a flash card app?"
        };

        var block3B = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = card3.Id,
            Side = CardSide.Back,
            Type = CardBlockType.Text,
            TextValue = "Too much writing hurts wrists."
        };

        var block4F = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = card4.Id,
            Side = CardSide.Front,
            Type = CardBlockType.Text,
            TextValue = "Is there a sync system?"
        };

        var block4B = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = card4.Id,
            Side = CardSide.Back,
            Type = CardBlockType.Text,
            TextValue = "Yes."
        };

        var block5F = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = card5.Id,
            Side = CardSide.Front,
            Type = CardBlockType.Text,
            TextValue = "Why is this an example question in advanced?"
        };

        var block5B = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = card5.Id,
            Side = CardSide.Back,
            Type = CardBlockType.Text,
            TextValue = "Ideas can be hard."
        };

        var deckCard1 = new DeckCard
        {
            DeckId = deckId1,
            CardId = card1.Id,
            Position = 0,
            Difficulty = CardDifficulty.Easy
        };

        var deckCard2 = new DeckCard
        {
            DeckId = deckId1,
            CardId = card2.Id,
            Position = 1,
            Difficulty = CardDifficulty.Easy
        };

        var deckCard3 = new DeckCard
        {
            DeckId = deckId1,
            CardId = card3.Id,
            Position = 2,
            Difficulty = CardDifficulty.Easy
        };

        var deckCard4 = new DeckCard
        {
            DeckId = deckId2,
            CardId = card4.Id,
            Position = 0,
            Difficulty = CardDifficulty.Medium
        };

        var deckCard5 = new DeckCard
        {
            DeckId = deckId2,
            CardId = card5.Id,
            Position = 1,
            Difficulty = CardDifficulty.Hard
        };

        await sender.Send(new CreateCardCommand(card1, [block1F, block1B], [deckCard1]), ct);
        await sender.Send(new CreateCardCommand(card2, [block2F, block2B], [deckCard2]), ct);
        await sender.Send(new CreateCardCommand(card3, [block3F, block3B], [deckCard3]), ct);
        await sender.Send(new CreateCardCommand(card4, [block4F, block4B], [deckCard4]), ct);
        await sender.Send(new CreateCardCommand(card5, [block5F, block5B], [deckCard5]), ct);
    }
}