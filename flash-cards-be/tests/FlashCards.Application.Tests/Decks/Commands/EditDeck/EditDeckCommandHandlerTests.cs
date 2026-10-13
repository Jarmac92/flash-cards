using FlashCards.Application.Common.Exceptions;
using FlashCards.Application.Decks.Commands.EditDeck;
using FlashCards.Application.Decks.DTOs;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using Moq;

namespace FlashCards.Application.Tests.Decks.Commands.EditDeck;

public class EditDeckCommandHandlerTests
{
    private readonly Mock<IDeckRepository> _deckRepository = new();
    private readonly Mock<ISyncRepository> _syncRepository = new();
    private readonly Mock<ISyncDataService> _syncDataService = new();
    private readonly Mock<IDeckUpdateService> _deckUpdateService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private EditDeckCommandHandler Handler => new(
        _deckRepository.Object,
        _syncRepository.Object,
        _syncDataService.Object,
        _deckUpdateService.Object,
        _unitOfWork.Object);

    private static Deck ValidDeck(
        Guid? id = null,
        string? name = null,
        DateTimeOffset? deletedAt = null) => new()
        {
            Id = id ?? Guid.NewGuid(),
            Name = name ?? "Example Deck",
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

    private static DeckChild ValidDeckChild(
        Guid? parentDeckId = null,
        Guid? childDeckId = null) => new()
        {
            ParentDeckId = parentDeckId ?? Guid.NewGuid(),
            ChildDeckId = childDeckId ?? Guid.NewGuid()
        };

    private static DeckUpdate ValidUpdate(
        DeckCard[]? deckCards = null,
        DeckChild[]? deckChildren = null) => new()
        {
            DeckCards = deckCards ?? [],
            DeckChildren = deckChildren ?? []
        };

    [Fact]
    public async Task Should_Edit_Deck_And_Return_Sync_Data()
    {
        var deckId = Guid.NewGuid();
        var cardId = Guid.NewGuid();
        var childId = Guid.NewGuid();

        var deck = ValidDeck(id: deckId);

        var deckCard = ValidDeckCard(
            cardId: cardId,
            deckId: deckId);

        var deckChild = ValidDeckChild(
            parentDeckId: deckId,
            childDeckId: childId);

        DeckCard[] deckCards = [deckCard];
        DeckChild[] deckChildren = [deckChild];

        var update = ValidUpdate(
            deckCards,
            deckChildren);

        _deckRepository
            .Setup(x => x.EditDeckAsync(
                deck,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deck);

        _deckUpdateService
            .Setup(x => x.UpdateDeckEntities(
                deckId,
                deckCards,
                deckChildren,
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

        var command = new EditDeckCommand(
            deck,
            deckCards,
            deckChildren);

        var result = await Handler.Handle(
            command,
            CancellationToken.None);

        _deckRepository.Verify(x => x.EditDeckAsync(
            deck,
            It.IsAny<CancellationToken>()),
            Times.Once);

        _deckUpdateService.Verify(x => x.UpdateDeckEntities(
            deckId,
            deckCards,
            deckChildren,
            It.IsAny<CancellationToken>()),
            Times.Once);

        _syncRepository.Verify(x => x.AddSyncChangeAsync(
            It.Is<SyncChange>(change =>
                change.EntityId == deckId &&
                change.EntityType == EntityType.Deck &&
                change.Operation == Operation.Update),
            It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _syncDataService.Verify(x => x.GetDeckSyncAsync(
            It.IsAny<Guid>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        Assert.NotNull(result);
        Assert.Equal(deck, result.Deck);
        Assert.Equal(deckCards, result.DeckCards);
        Assert.Equal(deckChildren, result.DeckChildren);
        Assert.Equal(sequence, result.Sequence);
    }

    [Fact]
    public async Task Should_Throw_NotFoundException_If_Deck_Not_Found()
    {
        var deckId = Guid.NewGuid();

        var deck = ValidDeck(id: deckId);
        var deckCard = ValidDeckCard(deckId: deckId);

        _deckRepository
            .Setup(x => x.EditDeckAsync(
                deck,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Deck?)null);

        var command = new EditDeckCommand(
            deck,
            [deckCard],
            []);

        var exception = await Assert.ThrowsAsync<NotFoundException>(
            () => Handler.Handle(
                command,
                CancellationToken.None));

        Assert.Equal(
            $"Deck {deck.Name} was not found.",
            exception.Message);

        _deckUpdateService.Verify(x => x.UpdateDeckEntities(
                It.IsAny<Guid>(),
                It.IsAny<DeckCard[]>(),
                It.IsAny<DeckChild[]>(),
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
    public async Task Should_Throw_ConflictException_If_Deck_Was_Deleted()
    {
        var deckId = Guid.NewGuid();

        var deck = ValidDeck(id: deckId);
        var deletedDeck = ValidDeck(
            id: deckId,
            deletedAt: DateTimeOffset.UtcNow);

        var deckCard = ValidDeckCard(deckId: deckId);

        _deckRepository
            .Setup(x => x.EditDeckAsync(
                deck,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deletedDeck);

        var command = new EditDeckCommand(
            deck,
            [deckCard],
            []);

        var exception = await Assert.ThrowsAsync<ConflictException<DeckSyncDto?>>(
            () => Handler.Handle(
                command,
                CancellationToken.None));

        Assert.Equal(
            "The deck was deleted since it was synchronized",
            exception.Message);

        _deckUpdateService.Verify(x => x.UpdateDeckEntities(
                It.IsAny<Guid>(),
                It.IsAny<DeckCard[]>(),
                It.IsAny<DeckChild[]>(),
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
    public async Task Should_Not_Continue_If_Deck_Update_Fails()
    {
        var deckId = Guid.NewGuid();

        var deck = ValidDeck(id: deckId);
        var deckCard = ValidDeckCard(deckId: deckId);

        _deckRepository
            .Setup(x => x.EditDeckAsync(
                deck,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deck);

        _deckUpdateService
            .Setup(x => x.UpdateDeckEntities(
                deckId,
                It.IsAny<DeckCard[]>(),
                It.IsAny<DeckChild[]>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException(
                "Failed to update deck entities."));

        var command = new EditDeckCommand(
            deck,
            [deckCard],
            []);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => Handler.Handle(
                command,
                CancellationToken.None));

        _deckUpdateService.Verify(x => x.UpdateDeckEntities(
            deckId,
            It.Is<DeckCard[]>(deckCards =>
                deckCards.Length == 1 &&
                deckCards[0] == deckCard),
            It.IsAny<DeckChild[]>(),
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
    public async Task Should_Throw_Conflict_With_Server_Data_When_Deck_Changed()
    {
        var deck = ValidDeck();

        var serverDeck = ValidDeck(
            id: deck.Id,
            name: "Server Version");

        var serverSync = new DeckSyncDto
        {
            Deck = serverDeck,
            DeckCards = [],
            DeckChildren = [],
            Sequence = 15
        };

        _deckRepository
            .Setup(x => x.EditDeckAsync(
                deck,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deck);

        _deckUpdateService
            .Setup(x => x.UpdateDeckEntities(
                deck.Id,
                It.IsAny<DeckCard[]>(),
                It.IsAny<DeckChild[]>(),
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
            .Setup(x => x.GetDeckSyncAsync(
                deck.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(serverSync);

        var command = new EditDeckCommand(
            deck,
            [],
            []);

        var exception =
            await Assert.ThrowsAsync<ConflictException<DeckSyncDto>>(
                () => Handler.Handle(
                    command,
                    CancellationToken.None));

        Assert.Equal(
            "The deck has changed since it was synchronized.",
            exception.Message);

        Assert.Equal(
            serverSync,
            exception.ServerValue);

        _syncDataService.Verify(x => x.GetDeckSyncAsync(
            deck.Id,
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Should_Throw_When_Deck_Not_Found_On_Concurrency_Exception()
    {
        var deck = ValidDeck();

        _deckRepository
            .Setup(x => x.EditDeckAsync(
                deck,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deck);

        _deckUpdateService
            .Setup(x => x.UpdateDeckEntities(
                deck.Id,
                It.IsAny<DeckCard[]>(),
                It.IsAny<DeckChild[]>(),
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
            .Setup(x => x.GetDeckSyncAsync(
                deck.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((DeckSyncDto?)null);

        var command = new EditDeckCommand(
            deck,
            [],
            []);

        var exception =
            await Assert.ThrowsAsync<NotFoundException>(
                () => Handler.Handle(
                    command,
                    CancellationToken.None));

        Assert.Equal(
            $"Deck {deck.Name} was not found.",
            exception.Message);

        _syncDataService.Verify(x => x.GetDeckSyncAsync(
            deck.Id,
            It.IsAny<CancellationToken>()),
            Times.Once);
    }
}