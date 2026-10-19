using FlashCards.Application.Common.Exceptions;
using FlashCards.Application.Decks.Commands.RestoreDeck;
using FlashCards.Application.Decks.DTOs;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using FlashCards.Testing.TestData;
using Moq;

namespace FlashCards.Application.Tests.Decks.Commands.RestoreDeck;

public class RestoreDeckCommandHandlerTests
{
    private readonly Mock<IDeckRepository> _deckRepository = new();
    private readonly Mock<ISyncRepository> _syncRepository = new();
    private readonly Mock<ISyncDataService> _syncDataService = new();
    private readonly Mock<IDeckUpdateService> _deckUpdateService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private RestoreDeckCommandHandler Handler => new(
        _deckRepository.Object,
        _syncRepository.Object,
        _syncDataService.Object,
        _deckUpdateService.Object,
        _unitOfWork.Object);

    [Fact]
    public async Task Should_Edit_Deck_And_Return_Sync_Data()
    {
        var deckId = Guid.NewGuid();
        var cardId = Guid.NewGuid();
        var childId = Guid.NewGuid();

        var deck = DeckFactory.ValidDeck(id: deckId);

        var deckCard = DeckCardFactory.ValidDeckCard(
            cardId: cardId,
            deckId: deckId);

        var deckChild = DeckChildFactory.ValidDeckChild(
            parentDeckId: deckId,
            childDeckId: childId);

        DeckCard[] deckCards = [deckCard];
        DeckChild[] deckChildren = [deckChild];

        var update = DeckUpdateFactory.ValidDeckUpdate(
            deckCards,
            deckChildren);

        _deckRepository
            .Setup(x => x.RestoreDeckAsync(
                deck,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((deck, false));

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

        var command = new RestoreDeckCommand(
            deck,
            deckCards,
            deckChildren);

        var result = await Handler.Handle(
            command,
            CancellationToken.None);

        _deckRepository.Verify(x => x.RestoreDeckAsync(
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
        Assert.Null(result.Deck.DeletedAt);
        Assert.Equal(deckCards, result.DeckCards);
        Assert.Equal(deckChildren, result.DeckChildren);
        Assert.Equal(sequence, result.Sequence);
    }

    [Fact]
    public async Task Should_Throw_If_Deck_Not_Found()
    {
        var deckId = Guid.NewGuid();

        var deck = DeckFactory.ValidDeck(id: deckId);
        var deckCard = DeckCardFactory.ValidDeckCard(deckId: deckId);
        var deckChild = DeckChildFactory.ValidDeckChild(parentDeckId: deckId);

        _deckRepository
            .Setup(x => x.RestoreDeckAsync(
                deck,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, false));

        var command = new RestoreDeckCommand(
            deck,
            [deckCard],
            [deckChild]);

        var exception =
            await Assert.ThrowsAsync<NotFoundException>(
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
    public async Task Should_Not_Continue_If_Deck_Update_Fails()
    {
        var deckId = Guid.NewGuid();

        var deck = DeckFactory.ValidDeck(id: deckId);
        var deckCard = DeckCardFactory.ValidDeckCard(deckId: deckId);

        _deckRepository
            .Setup(x => x.RestoreDeckAsync(
                deck,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((deck, false));

        _deckUpdateService
            .Setup(x => x.UpdateDeckEntities(
                deckId,
                It.IsAny<DeckCard[]>(),
                It.IsAny<DeckChild[]>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException(
                "Failed to update deck entities."));

        var command = new RestoreDeckCommand(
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
    public async Task Should_Throw_Conflict_If_Deck_Not_Deleted()
    {
        var deckId = Guid.NewGuid();

        var deck = DeckFactory.ValidDeck(id: deckId);
        deck.DeletedAt = null;
        var deckCard = DeckCardFactory.ValidDeckCard(deckId: deckId);
        var deckChild = DeckChildFactory.ValidDeckChild(parentDeckId: deckId);

        var serverDeck = DeckFactory.ValidDeck(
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
            .Setup(x => x.RestoreDeckAsync(
                deck,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((deck, true));

        _syncDataService
            .Setup(x => x.GetDeckSyncAsync(
                deck.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(serverSync);

        var command = new RestoreDeckCommand(
            deck,
            [deckCard],
            [deckChild]);

        var exception =
            await Assert.ThrowsAsync<ConflictException<DeckSyncDto>>(
                () => Handler.Handle(
                    command,
                    CancellationToken.None));

         Assert.Equal(
            "The deck was already restored since it was synchronized",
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
    public async Task Should_Throw_Conflict_With_Server_Data_When_Deck_Changed()
    {
        var deck = DeckFactory.ValidDeck();

        var serverDeck = DeckFactory.ValidDeck(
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
            .Setup(x => x.RestoreDeckAsync(
                deck,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((deck, false));

        _deckUpdateService
            .Setup(x => x.UpdateDeckEntities(
                deck.Id,
                It.IsAny<DeckCard[]>(),
                It.IsAny<DeckChild[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(DeckUpdateFactory.ValidDeckUpdate());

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

        var command = new RestoreDeckCommand(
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
    public async Task Should_Throw_Conflict_With_Null_Server_Data_When_Deck_Was_Deleted()
    {
        var deck = DeckFactory.ValidDeck();

        _deckRepository
            .Setup(x => x.RestoreDeckAsync(
                deck,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((deck, false));

        _deckUpdateService
            .Setup(x => x.UpdateDeckEntities(
                deck.Id,
                It.IsAny<DeckCard[]>(),
                It.IsAny<DeckChild[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(DeckUpdateFactory.ValidDeckUpdate());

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

        var command = new RestoreDeckCommand(
            deck,
            [],
            []);

        var exception =
            await Assert.ThrowsAsync<ConflictException<DeckSyncDto?>>(
                () => Handler.Handle(
                    command,
                    CancellationToken.None));

        Assert.Equal(
            "The deck was deleted since it was synchronized",
            exception.Message);

        Assert.Null(exception.ServerValue);

        _syncDataService.Verify(x => x.GetDeckSyncAsync(
            deck.Id,
            It.IsAny<CancellationToken>()),
            Times.Once);
    }
}