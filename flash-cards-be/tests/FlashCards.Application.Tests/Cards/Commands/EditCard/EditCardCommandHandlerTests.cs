using FlashCards.Application.Cards.Commands.EditCard;
using FlashCards.Application.Cards.DTOs;
using FlashCards.Application.Common.Exceptions;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using Moq;

namespace FlashCards.Application.Tests.Cards.Commands.EditCard;

public class EditCardCommandHandlerTests
{
    private readonly Mock<ICardRepository> _cardRepository = new();
    private readonly Mock<ISyncRepository> _syncRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ISyncDataService> _syncDataService = new();
    private readonly Mock<ICardUpdateService> _cardUpdateService = new();

    private EditCardCommandHandler Handler => new(
        _cardRepository.Object,
        _syncRepository.Object,
        _syncDataService.Object,
        _cardUpdateService.Object,
        _unitOfWork.Object);

    private static FlashCard ValidCard(
        Guid? id = null,
        string? name = null,
        DateTimeOffset? deletedAt =  null) => new()
        {
            Id = id ?? Guid.NewGuid(),
            Name = name ?? "Example Card",
            DeletedAt = deletedAt ?? null
        };

    private static DeckCard ValidDeckCard(
        Guid? cardId = null,
        Guid? deckId = null,
        int? position = null,
        CardDifficulty? difficulty = null) => new()
        {
            CardId = cardId ?? Guid.NewGuid(),
            DeckId = deckId ?? Guid.NewGuid(),
            Position = position ?? 1,
            Difficulty = difficulty ?? CardDifficulty.Easy
        };

    private static CardBlock ValidBlock(
        Guid? id = null,
        Guid? cardId = null,
        CardSide? side = null,
        CardBlockType? type = null,
        string? textValue = null) => new()
        {
            Id = id ?? Guid.NewGuid(),
            CardId = cardId ?? Guid.NewGuid(),
            Side = side ?? CardSide.Front,
            Type = type ?? CardBlockType.Text,
            TextValue = textValue ?? "Question"
        };

    private static CardUpdate ValidUpdate(
        CardBlock[]? blocks = null,
        DeckCard[]? deckCards = null) => new()
        {
            Blocks = blocks ?? [],
            DeckCards = deckCards ?? []
        };

    [Fact]
    public async Task Should_Edit_Card_And_Return_Sync_Data()
    {
        var cardId = Guid.NewGuid();
        var deckId = Guid.NewGuid();

        var card = ValidCard(id: cardId);
        var block = ValidBlock(cardId: cardId);
        var deckCard = ValidDeckCard(
            cardId: cardId,
            deckId: deckId);

        CardBlock[] blocks = [block];
        DeckCard[] deckCards = [deckCard];

        var update = ValidUpdate(blocks, deckCards);

        _cardRepository
            .Setup(x => x.EditCardAsync(
                card,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(card);

        _cardUpdateService
            .Setup(x => x.UpdateCardEntities(
                card.Id,
                blocks,
                deckCards,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(update);

        const long sequence = 10;

        _syncRepository
            .Setup(x => x.AddSyncChangeAsync(
                It.IsAny<SyncChange>(),
                It.IsAny<CancellationToken>()))
            .Callback<SyncChange, CancellationToken>((change, _) =>
            {
                change.Sequence = sequence;
            })
            .Returns(Task.CompletedTask);

        var command = new EditCardCommand(
            card,
            blocks,
            deckCards);

        var result = await Handler.Handle(
            command,
            CancellationToken.None);

        _cardRepository.Verify(x => x.EditCardAsync(
            card,
            It.IsAny<CancellationToken>()),
            Times.Once);

        _cardUpdateService.Verify(x => x.UpdateCardEntities(
            cardId,
            blocks,
            deckCards,
            It.IsAny<CancellationToken>()),
            Times.Once);

        _syncRepository.Verify(x => x.AddSyncChangeAsync(
            It.Is<SyncChange>(change =>
                change.EntityId == cardId &&
                change.EntityType == EntityType.FlashCard &&
                change.Operation == Operation.Update),
            It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _syncDataService.Verify(x => x.GetCardSyncAsync(
            It.IsAny<Guid>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        Assert.NotNull(result);
        Assert.Equal(card, result.Card);
        Assert.Equal(blocks, result.Blocks);
        Assert.Equal(deckCards, result.DeckCards);
        Assert.Equal(sequence, result.Sequence);
    }

    [Fact]
    public async Task Should_Throw_NotFoundException_If_Card_Not_Found()
    {
        var cardId = Guid.NewGuid();

        var card = ValidCard(id: cardId);
        var block = ValidBlock(cardId: cardId);
        var deckCard = ValidDeckCard(cardId: cardId);

        _cardRepository
            .Setup(x => x.EditCardAsync(
                card,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((FlashCard?)null);

        var command = new EditCardCommand(
            card,
            [block],
            [deckCard]);

        var exception = await Assert.ThrowsAsync<NotFoundException>(
            () => Handler.Handle(
                command,
                CancellationToken.None));

        Assert.Equal(
            $"Card {card.Name} was not found.",
            exception.Message);

        _cardUpdateService.Verify(x => x.UpdateCardEntities(
                It.IsAny<Guid>(),
                It.IsAny<CardBlock[]>(),
                It.IsAny<DeckCard[]>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _syncRepository.Verify(x => x.AddSyncChangeAsync(
                It.IsAny<SyncChange>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Should_Throw_ConflictException_If_Card_Was_Deleted()
    {
        var cardId = Guid.NewGuid();

        var card = ValidCard(id: cardId);
        var deletedCard = ValidCard(
            id: cardId,
            deletedAt: DateTimeOffset.UtcNow);

        var block = ValidBlock(cardId: cardId);
        var deckCard = ValidDeckCard(cardId: cardId);

        _cardRepository
            .Setup(x => x.EditCardAsync(
                card,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deletedCard);

        var command = new EditCardCommand(
            card,
            [block],
            [deckCard]);

        var exception = await Assert.ThrowsAsync<ConflictException<CardSyncDto?>>(
            () => Handler.Handle(
                command,
                CancellationToken.None));

        Assert.Equal(
            "The card was deleted since it was synchronized",
            exception.Message);

        _cardUpdateService.Verify(x => x.UpdateCardEntities(
                It.IsAny<Guid>(),
                It.IsAny<CardBlock[]>(),
                It.IsAny<DeckCard[]>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _syncRepository.Verify(x => x.AddSyncChangeAsync(
                It.IsAny<SyncChange>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Should_Not_Continue_If_Card_Update_Fails()
    {
        var cardId = Guid.NewGuid();

        var card = ValidCard(id: cardId);
        var block = ValidBlock(cardId: cardId);
        var deckCard = ValidDeckCard(cardId: cardId);

        _cardRepository
            .Setup(x => x.EditCardAsync(
                card,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(card);

        _cardUpdateService
            .Setup(x => x.UpdateCardEntities(
                cardId,
                It.IsAny<CardBlock[]>(),
                It.IsAny<DeckCard[]>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException(
                "Failed to update card entities."));

        var command = new EditCardCommand(
            card,
            [block],
            [deckCard]);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => Handler.Handle(
                command,
                CancellationToken.None));

        _cardUpdateService.Verify(x => x.UpdateCardEntities(
            cardId,
            It.Is<CardBlock[]>(blocks =>
                blocks.Length == 1 &&
                blocks[0] == block),
            It.Is<DeckCard[]>(deckCards =>
                deckCards.Length == 1 &&
                deckCards[0] == deckCard),
            It.IsAny<CancellationToken>()),
            Times.Once);

        _syncRepository.Verify(x => x.AddSyncChangeAsync(
            It.IsAny<SyncChange>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Should_Throw_Conflict_With_Server_Data_When_Card_Changed()
    {
        var cardId = Guid.NewGuid();
        var card = ValidCard(id: cardId);

        var serverCard = ValidCard(
            id: cardId,
            name: "Server Version");

        var serverSync = new CardSyncDto
        {
            Card = serverCard,
            Blocks = [],
            DeckCards = [],
            Sequence = 15
        };

        _cardRepository
            .Setup(x => x.EditCardAsync(
                card,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(card);

        _cardUpdateService
            .Setup(x => x.UpdateCardEntities(
                cardId,
                It.IsAny<CardBlock[]>(),
                It.IsAny<DeckCard[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ValidUpdate());

        _syncRepository
            .Setup(x => x.AddSyncChangeAsync(
                It.IsAny<SyncChange>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _unitOfWork
            .Setup(x => x.SaveChangesAsync(
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyException());

        _syncDataService
            .Setup(x => x.GetCardSyncAsync(
                cardId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(serverSync);

        var command = new EditCardCommand(
            card,
            [],
            []);

        var exception =
            await Assert.ThrowsAsync<ConflictException<CardSyncDto>>(
                () => Handler.Handle(
                    command,
                    CancellationToken.None));

        Assert.Equal(
            "The card has changed since it was synchronized.",
            exception.Message);

        Assert.Equal(
            serverSync,
            exception.ServerValue);

        _syncDataService.Verify(x => x.GetCardSyncAsync(
            cardId,
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Should_Throw_When_Card_Not_Found_On_Concurrency_Exception()
    {
        var cardId = Guid.NewGuid();
        var card = ValidCard(id: cardId);

        var serverCard = ValidCard(
            id: cardId,
            name: "Server Version",
            deletedAt: DateTimeOffset.UtcNow);

        var serverSync = new CardSyncDto
        {
            Card = serverCard,
            Blocks = [],
            DeckCards = [],
            Sequence = 15
        };

        _cardRepository
            .Setup(x => x.EditCardAsync(
                card,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(card);

        _cardUpdateService
            .Setup(x => x.UpdateCardEntities(
                cardId,
                It.IsAny<CardBlock[]>(),
                It.IsAny<DeckCard[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ValidUpdate());

        _syncRepository
            .Setup(x => x.AddSyncChangeAsync(
                It.IsAny<SyncChange>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _unitOfWork
            .Setup(x => x.SaveChangesAsync(
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyException());

        _syncDataService
            .Setup(x => x.GetCardSyncAsync(
                cardId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((CardSyncDto?)null);

        var command = new EditCardCommand(
            card,
            [],
            []);

        var exception =
            await Assert.ThrowsAsync<NotFoundException>(
                () => Handler.Handle(
                    command,
                    CancellationToken.None));

        Assert.Equal(
            $"Card {card.Name} was not found.",
            exception.Message);

        _syncDataService.Verify(x => x.GetCardSyncAsync(
            cardId,
            It.IsAny<CancellationToken>()),
            Times.Once);
    }
}