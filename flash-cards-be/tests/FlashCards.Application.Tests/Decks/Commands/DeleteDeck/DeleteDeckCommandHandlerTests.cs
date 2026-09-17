using FlashCards.Application.Common.DTOs;
using FlashCards.Application.Common.Exceptions;
using FlashCards.Application.Decks.Commands.DeleteDeck;
using FlashCards.Application.Decks.DTOs;
using FlashCards.Application.Interfaces;
using FlashCards.Application.Tests.TestData;
using FlashCards.Domain.Entities;
using Moq;

namespace FlashCards.Application.Tests.Decks.Commands.DeleteDeck;

public class DeleteDeckCommandHandlerTests
{
    private readonly Mock<IDeckRepository> _deckRepository = new();
    private readonly Mock<ISyncRepository> _syncRepository = new();
    private readonly Mock<ISyncDataService> _syncDataService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private DeleteDeckCommandHandler Handler => new(
        _deckRepository.Object,
        _syncRepository.Object,
        _syncDataService.Object,
        _unitOfWork.Object);

    [Fact]
    public async Task Should_Delete_Deck()
    {
        var deckId = Guid.NewGuid();

        var deck = DeckFactory.ValidDeck(id: deckId);
        var deleteItem = new DeleteItem(deckId, deck.Version);

        _deckRepository
        .Setup(x => x.DeleteDecksAsync(
            It.Is<DeleteItem[]>(ids =>
                ids.Length == 1 &&
                ids[0].Id == deckId),
            It.IsAny<CancellationToken>()))
        .ReturnsAsync([deck]);

        var sequence = 10L;

        _syncRepository
            .Setup(x => x.AddSyncChangeAsync(
                It.IsAny<SyncChange>(),
                It.IsAny<CancellationToken>()))
            .Callback<SyncChange, CancellationToken>((change, _) =>
            {
                change.Sequence = sequence;
            })
            .Returns(Task.CompletedTask);

        var command = new DeleteDeckCommand([deleteItem]);

        var result = await Handler.Handle(command, CancellationToken.None);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _syncDataService.Verify(
            x => x.GetCardSyncsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        Assert.Single(result);

        var deletedDeck = result[0];

        Assert.Equal(deck, deletedDeck.Deck);
        Assert.Equal(sequence, deletedDeck.Sequence);
    }

    [Fact]
    public async Task Should_Return_Empty_If_Deck_Not_Found()
    {
        var deckId = Guid.NewGuid();
        var deleteItem = new DeleteItem(deckId, 1);

        _deckRepository
        .Setup(x => x.DeleteDecksAsync(
            It.Is<DeleteItem[]>(ids =>
                ids.Length == 1 &&
                ids[0].Id == deckId),
            It.IsAny<CancellationToken>()))
        .ReturnsAsync([]);

        var result = await Handler.Handle(new DeleteDeckCommand([deleteItem]), CancellationToken.None);

        Assert.Empty(result);

        _syncRepository.Verify(
            x => x.AddSyncChangeAsync(
                It.IsAny<SyncChange>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);

        _syncDataService.Verify(
            x => x.GetCardSyncsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Should_Throw_Conflict_Exception_When_Deck_Version_Has_Changed()
    {
        var deckId = Guid.NewGuid();

        var deck = DeckFactory.ValidDeck(id: deckId);
        var deleteItem = new DeleteItem(deckId, deck.Version);

        _deckRepository
            .Setup(x => x.DeleteDecksAsync(
                It.Is<DeleteItem[]>(items =>
                    items.Length == 1 &&
                    items[0] == deleteItem),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([deck]);

        _syncRepository
            .Setup(x => x.AddSyncChangeAsync(
                It.IsAny<SyncChange>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyException());

        var serverDeck = DeckFactory.ValidDeck(id: deckId);
        serverDeck.Version = deck.Version + 1;

        var serverSync = new DeckSyncDto
        {
            Deck = serverDeck,
            DeckCards = [],
            DeckChildren = []
        };

        _syncDataService
            .Setup(x => x.GetDeckSyncsAsync(
                It.Is<Guid[]>(ids =>
                    ids.Length == 1 &&
                    ids[0] == deckId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([serverSync]);

        var command = new DeleteDeckCommand([deleteItem]);

        var exception = await Assert.ThrowsAsync<ConflictException<IReadOnlyList<DeckSyncDto>>>(
            () => Handler.Handle(command, CancellationToken.None));

        Assert.Equal(
            "One or more decks have changed since they were synchronized.",
            exception.Message);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _syncDataService.Verify(
            x => x.GetDeckSyncsAsync(
                It.Is<Guid[]>(ids =>
                    ids.Length == 1 &&
                    ids[0] == deckId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Should_Only_Include_Decks_With_Different_Versions_In_Conflict()
    {
        var deck1Id = Guid.NewGuid();
        var deck2Id = Guid.NewGuid();

        var deck1 = DeckFactory.ValidDeck(id: deck1Id);
        var deck2 = DeckFactory.ValidDeck(id: deck2Id);

        var deleteItem1 = new DeleteItem(deck1Id, deck1.Version);
        var deleteItem2 = new DeleteItem(deck2Id, deck2.Version);

        _deckRepository
            .Setup(x => x.DeleteDecksAsync(
                It.IsAny<DeleteItem[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([deck1, deck2]);

        _syncRepository
            .Setup(x => x.AddSyncChangeAsync(
                It.IsAny<SyncChange>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyException());

        var serverDeck1 = DeckFactory.ValidDeck(id: deck1Id);
        serverDeck1.Version = deck1.Version + 1;

        var serverDeck2 = DeckFactory.ValidDeck(id: deck2Id);
        serverDeck2.Version = deck2.Version;

        var serverSync1 = new DeckSyncDto
        {
            Deck = serverDeck1,
            DeckCards = [],
            DeckChildren = []
        };

        var serverSync2 = new DeckSyncDto
        {
            Deck = serverDeck2,
            DeckCards = [],
            DeckChildren = []
        };

        _syncDataService
            .Setup(x => x.GetDeckSyncsAsync(
                It.Is<Guid[]>(ids =>
                    ids.Length == 2 &&
                    ids.Contains(deck1Id) &&
                    ids.Contains(deck2Id)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([serverSync1, serverSync2]);

        var command = new DeleteDeckCommand([deleteItem1, deleteItem2]);

        var exception =
            await Assert.ThrowsAsync<ConflictException<IReadOnlyList<DeckSyncDto>>>(
                () => Handler.Handle(command, CancellationToken.None));

        Assert.Single(exception.Value);
        Assert.Equal(deck1Id, exception.Value[0].Deck.Id);
        Assert.Equal(deck1.Version + 1, exception.Value[0].Deck.Version);
    }
}