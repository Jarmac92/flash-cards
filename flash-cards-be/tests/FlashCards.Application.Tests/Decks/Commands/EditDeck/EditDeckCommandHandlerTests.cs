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
    private readonly Mock<IDeckCardRepository> _deckCardRepository = new();
    private readonly Mock<IDeckChildRepository> _deckChildRepository = new();
    private readonly Mock<ISyncRepository> _syncRepository = new();
    private readonly Mock<ISyncDataService> _syncDataService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private EditDeckCommandHandler Handler => new(
        _deckRepository.Object,
        _deckCardRepository.Object,
        _deckChildRepository.Object,
        _syncRepository.Object,
        _syncDataService.Object,
        _unitOfWork.Object);

    private static Deck ValidDeck(Guid? id = null, string? name = null) => new()
    {
        Id = id ?? Guid.NewGuid(),
        Name = name ?? "Example Deck"
    };

    private static DeckCard ValidDeckCard(Guid? cardId = null, Guid? deckId = null, int? position = null, CardDifficulty? difficulty = null) => new()
    {
        CardId = cardId ?? Guid.NewGuid(),
        DeckId = deckId ?? Guid.NewGuid(),
        Position = position ?? 1,
        Difficulty = difficulty ?? CardDifficulty.Easy
    };

    private static DeckChild ValidDeckChild(Guid? parentDeckId = null, Guid? childDeckId = null) => new()
    {
        ParentDeckId = parentDeckId ?? Guid.NewGuid(),
        ChildDeckId = childDeckId ?? Guid.NewGuid()
    };

    [Fact]
    public async Task Should_Edit_Deck_And_Add_New_Deck_Card()
    {
        var cardId = Guid.NewGuid();
        var deckId = Guid.NewGuid();

        var deck = ValidDeck(id: deckId);

        var deckCard = ValidDeckCard(cardId: cardId, deckId: deckId);

        _deckRepository
            .Setup(x => x.EditDeckAsync(
                deck,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deck);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.Is<Guid[]>(deckIds =>
                    deckIds.Length == 1 &&
                    deckIds[0] == deckId),
                It.Is<Guid[]>(ids => ids.Length == 0),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _deckCardRepository
            .Setup(x => x.AddDeckCardsAsync(
                It.Is<DeckCard[]>(deckCards =>
                    deckCards.Length == 1 &&
                    deckCards[0] == deckCard),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([deckCard]);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenAsync(
                deckId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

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

        var command = new EditDeckCommand(deck, [deckCard], []);

        var result = await Handler.Handle(command, CancellationToken.None);

        _deckCardRepository.Verify(x => x.AddDeckCardsAsync(
            It.Is<DeckCard[]>(deckCards =>
                deckCards.Length == 1 &&
                deckCards[0] == deckCard),
            It.IsAny<CancellationToken>()),
            Times.Once);

        _deckCardRepository.Verify(x => x.EditDeckCardsByCardAsync(
            It.IsAny<Guid>(),
            It.IsAny<DeckCard[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _deckCardRepository.Verify(x => x.DeleteDeckCardsByCardAsync(
            It.IsAny<Guid>(),
            It.IsAny<Guid[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _syncDataService.Verify(x => x.GetCardSyncAsync(
            It.IsAny<Guid>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        Assert.NotNull(result);
        Assert.Equal(deck, result.Deck);
        Assert.Equal([deckCard], result.DeckCards);
        Assert.Empty(result.DeckChildren);
        Assert.Equal(sequence, result.Sequence);
    }

    [Fact]
    public async Task Should_Edit_Deck_Without_Changing_Deck_Cards_When_Both_Are_Empty()
    {
        var deckId = Guid.NewGuid();

        var deck = ValidDeck(deckId);

        _deckRepository
            .Setup(x => x.EditDeckAsync(
                deck,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deck);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.Is<Guid[]>(deckIds =>
                    deckIds.Length == 1 &&
                    deckIds[0] == deckId),
                It.Is<Guid[]>(ids => ids.Length == 0),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenAsync(
                deckId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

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

        var command = new EditDeckCommand(deck, [], []);

        var result = await Handler.Handle(command, CancellationToken.None);

        _deckCardRepository.Verify(x => x.AddDeckCardsAsync(
            It.IsAny<DeckCard[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _deckCardRepository.Verify(x => x.EditDeckCardsByCardAsync(
            It.IsAny<Guid>(),
            It.IsAny<DeckCard[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _deckCardRepository.Verify(x => x.DeleteDeckCardsByCardAsync(
            It.IsAny<Guid>(),
            It.IsAny<Guid[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        Assert.NotNull(result);
        Assert.Equal(deck, result.Deck);
        Assert.Empty(result.DeckCards);
        Assert.Empty(result.DeckChildren);
        Assert.Equal(sequence, result.Sequence);
    }

    [Fact]
    public async Task Should_Return_Null_If_Deck_Not_Found()
    {
        var cardId = Guid.NewGuid();
        var deckId = Guid.NewGuid();

        var deck = ValidDeck(id: deckId);

        var deckCard = ValidDeckCard(cardId: cardId, deckId: deckId);

        _deckRepository
            .Setup(x => x.EditDeckAsync(
                It.Is<Deck>(d => d == deck),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Deck?)null);

        var command = new EditDeckCommand(deck, [deckCard], []);

        var result = await Handler.Handle(command, CancellationToken.None);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);

        _syncRepository.Verify(x => x.AddSyncChangeAsync(
            It.IsAny<SyncChange>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        Assert.Null(result);
    }

    [Fact]
    public async Task Should_Edit_Existing_Deck_Card_When_Values_Changed()
    {
        var cardId = Guid.NewGuid();
        var deckId = Guid.NewGuid();

        var deck = ValidDeck(id: deckId);

        var existingDeckCard = ValidDeckCard(cardId: cardId, deckId: deckId);
        var requestedDeckCard = ValidDeckCard(cardId: cardId, deckId: deckId, difficulty: CardDifficulty.Hard, position: 3);

        _deckRepository
            .Setup(x => x.EditDeckAsync(
                deck,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deck);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.Is<Guid[]>(deckIds =>
                    deckIds.Length == 1 &&
                    deckIds[0] == deckId),
                It.Is<Guid[]>(ids => ids.Length == 0),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([existingDeckCard]);

        _deckCardRepository
            .Setup(x => x.EditDeckCardsByDeckAsync(
                deckId,
                It.Is<DeckCard[]>(deckCards =>
                    deckCards.Length == 1 &&
                    deckCards[0] == requestedDeckCard),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([requestedDeckCard]);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenAsync(
                deckId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _syncRepository
            .Setup(x => x.AddSyncChangeAsync(
                It.IsAny<SyncChange>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var command = new EditDeckCommand(
            deck,
            [requestedDeckCard],
            []);

        var result = await Handler.Handle(command, CancellationToken.None);

        _deckCardRepository.Verify(x => x.EditDeckCardsByDeckAsync(
            deckId,
            It.Is<DeckCard[]>(deckCards =>
                deckCards.Length == 1 &&
                deckCards[0] == requestedDeckCard),
            It.IsAny<CancellationToken>()),
            Times.Once);

        _deckCardRepository.Verify(x => x.AddDeckCardsAsync(
            It.IsAny<DeckCard[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _deckCardRepository.Verify(x => x.DeleteDeckCardsByDeckAsync(
            It.IsAny<Guid>(),
            It.IsAny<Guid[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        Assert.NotNull(result);
        Assert.Equal([requestedDeckCard], result.DeckCards);
    }

    [Fact]
    public async Task Should_Delete_Deck_Card_Missing_From_Request()
    {
        var cardId = Guid.NewGuid();
        var deckId = Guid.NewGuid();

        var deck = ValidDeck(id: deckId);

        var existingDeckCard = ValidDeckCard(cardId: cardId, deckId: deckId);

        _deckRepository
            .Setup(x => x.EditDeckAsync(
                deck,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deck);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.Is<Guid[]>(deckIds =>
                    deckIds.Length == 1 &&
                    deckIds[0] == deckId),
                It.Is<Guid[]>(ids => ids.Length == 0),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([existingDeckCard]);

        _deckCardRepository
            .Setup(x => x.DeleteDeckCardsByDeckAsync(
                deckId,
                It.Is<Guid[]>(cardIds =>
                    cardIds.Length == 1 &&
                    cardIds[0] == cardId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenAsync(
                deckId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _syncRepository
            .Setup(x => x.AddSyncChangeAsync(
                It.IsAny<SyncChange>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var command = new EditDeckCommand(deck, [], []);

        var result = await Handler.Handle(command, CancellationToken.None);

        _deckCardRepository.Verify(x => x.DeleteDeckCardsByDeckAsync(
            deckId,
            It.Is<Guid[]>(cardIds =>
                cardIds.Length == 1 &&
                cardIds[0] == cardId),
            It.IsAny<CancellationToken>()),
            Times.Once);

        _deckCardRepository.Verify(x => x.AddDeckCardsAsync(
            It.IsAny<DeckCard[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _deckCardRepository.Verify(x => x.EditDeckCardsByCardAsync(
            It.IsAny<Guid>(),
            It.IsAny<DeckCard[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        Assert.NotNull(result);
        Assert.Empty(result.DeckCards);
    }

    [Fact]
    public async Task Should_Return_Null_When_Adding_Deck_Cards_Fails()
    {
        var deckId = Guid.NewGuid();
        var deckCard = ValidDeckCard(deckId: deckId);

        var deck = ValidDeck(id: deckId);

        _deckRepository
            .Setup(x => x.EditDeckAsync(
                deck,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deck);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _deckCardRepository
            .Setup(x => x.AddDeckCardsAsync(
                It.IsAny<DeckCard[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var command = new EditDeckCommand(deck, [deckCard], []);

        var result = await Handler.Handle(command, CancellationToken.None);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);

        _syncRepository.Verify(x => x.AddSyncChangeAsync(
            It.IsAny<SyncChange>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        Assert.Null(result);
    }

    [Fact]
    public async Task Should_Return_Null_When_Editing_Deck_Cards_Fails()
    {
        var cardId = Guid.NewGuid();
        var deckId = Guid.NewGuid();

        var deck = ValidDeck(id: deckId);

        var existing = ValidDeckCard(cardId: cardId, deckId: deckId);
        var requested = ValidDeckCard(cardId: cardId, deckId: deckId, difficulty: CardDifficulty.Hard, position: 2);

        _deckRepository
            .Setup(x => x.EditDeckAsync(
                deck,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deck);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([existing]);

        _deckCardRepository
            .Setup(x => x.EditDeckCardsByDeckAsync(
                deckId,
                It.IsAny<DeckCard[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((DeckCard[]?)null);

        var command = new EditDeckCommand(deck, [requested], []);

        var result = await Handler.Handle(command, CancellationToken.None);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);

        _syncRepository.Verify(x => x.AddSyncChangeAsync(
            It.IsAny<SyncChange>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        Assert.Null(result);
    }

    [Fact]
    public async Task Should_Return_Null_When_Deleting_Deck_Cards_Fails()
    {
        var deckId = Guid.NewGuid();

        var deck = ValidDeck(id: deckId);

        var existing = ValidDeckCard(deckId: deckId);

        _deckRepository
            .Setup(x => x.EditDeckAsync(
                deck,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deck);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([existing]);

        _deckCardRepository
            .Setup(x => x.DeleteDeckCardsByDeckAsync(
                deckId,
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var command = new EditDeckCommand(deck, [], []);

        var result = await Handler.Handle(command, CancellationToken.None);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);

        _syncRepository.Verify(x => x.AddSyncChangeAsync(
            It.IsAny<SyncChange>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        Assert.Null(result);
    }

    [Fact]
    public async Task Should_Not_Edit_Unchanged_Deck_Card()
    {
        var deckId = Guid.NewGuid();

        var deck = ValidDeck(id: deckId);

        var existing = ValidDeckCard(deckId: deckId);
        var requested = ValidDeckCard(cardId: existing.CardId, deckId: existing.DeckId, difficulty: existing.Difficulty, position: existing.Position);

        _deckRepository
            .Setup(x => x.EditDeckAsync(
                deck,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deck);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([existing]);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenAsync(
                deckId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _syncRepository
            .Setup(x => x.AddSyncChangeAsync(
                It.IsAny<SyncChange>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var command = new EditDeckCommand(deck, [requested], []);

        var result = await Handler.Handle(command, CancellationToken.None);

        _deckCardRepository.Verify(x => x.AddDeckCardsAsync(
            It.IsAny<DeckCard[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _deckCardRepository.Verify(x => x.EditDeckCardsByDeckAsync(
            It.IsAny<Guid>(),
            It.IsAny<DeckCard[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _deckCardRepository.Verify(x => x.DeleteDeckCardsByDeckAsync(
            It.IsAny<Guid>(),
            It.IsAny<Guid[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        Assert.NotNull(result);
        Assert.Equal([requested], result.DeckCards);
    }

    [Fact]
    public async Task Should_Delete_Deck_Child_Missing_From_Request()
    {
        var childId = Guid.NewGuid();
        var deckId = Guid.NewGuid();

        var deck = ValidDeck(id: deckId);

        var existingDeckChild = ValidDeckChild(parentDeckId: deckId, childDeckId: childId);

        _deckRepository
            .Setup(x => x.EditDeckAsync(
                deck,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deck);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenAsync(
                deckId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([existingDeckChild]);

        _deckChildRepository
            .Setup(x => x.DeleteDeckChildrenAsync(
                deckId,
                It.Is<Guid[]>(childIds =>
                    childIds.Length == 1 &&
                    childIds[0] == childId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _syncRepository
            .Setup(x => x.AddSyncChangeAsync(
                It.IsAny<SyncChange>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var command = new EditDeckCommand(deck, [], []);

        var result = await Handler.Handle(command, CancellationToken.None);

        _deckChildRepository.Verify(x => x.DeleteDeckChildrenAsync(
            deckId,
            It.Is<Guid[]>(childIds =>
                    childIds.Length == 1 &&
                    childIds[0] == childId),
            It.IsAny<CancellationToken>()),
            Times.Once);

        _deckChildRepository.Verify(x => x.AddDeckChildrenAsync(
            It.IsAny<DeckChild[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        Assert.NotNull(result);
        Assert.Empty(result.DeckChildren);
    }

    [Fact]
    public async Task Should_Return_Null_When_Adding_Deck_Children_Fails()
    {
        var deckId = Guid.NewGuid();
        var deckChild = ValidDeckChild(parentDeckId: deckId);

        var deck = ValidDeck(id: deckId);

        _deckRepository
            .Setup(x => x.EditDeckAsync(
                deck,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deck);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _deckChildRepository
            .Setup(x => x.AddDeckChildrenAsync(
                It.IsAny<DeckChild[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var command = new EditDeckCommand(deck, [], [deckChild]);

        var result = await Handler.Handle(command, CancellationToken.None);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);

        _syncRepository.Verify(x => x.AddSyncChangeAsync(
            It.IsAny<SyncChange>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        Assert.Null(result);
    }

    [Fact]
    public async Task Should_Return_Null_When_Deleting_Deck_Children_Fails()
    {
        var deckId = Guid.NewGuid();

        var deck = ValidDeck(id: deckId);

        var existing = ValidDeckChild(parentDeckId: deckId);

        _deckRepository
            .Setup(x => x.EditDeckAsync(
                deck,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deck);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([existing]);

        _deckChildRepository
            .Setup(x => x.DeleteDeckChildrenAsync(
                deckId,
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var command = new EditDeckCommand(deck, [], []);

        var result = await Handler.Handle(command, CancellationToken.None);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);

        _syncRepository.Verify(x => x.AddSyncChangeAsync(
            It.IsAny<SyncChange>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        Assert.Null(result);
    }

    [Fact]
    public async Task Should_Throw_Conflict_With_Server_Data_When_Card_Changed()
    {
        var deck = ValidDeck();

        var serverDeck = ValidDeck(id: deck.Id, name: "Server Version");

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

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()
            )).ReturnsAsync([]);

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

        var command = new EditDeckCommand(deck, [], []);

        var exception = await Assert.ThrowsAsync<ConflictException<DeckSyncDto>>(
            () => Handler.Handle(command, CancellationToken.None));

        Assert.Equal(
            "The deck has changed since it was synchronized.",
            exception.Message);

        Assert.Equal(serverSync, exception.ServerValue);

        _syncDataService.Verify(x => x.GetDeckSyncAsync(
            deck.Id,
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Should_Throw_Conflict_With_Null_Server_Data_When_Card_Was_Deleted()
    {
        var deck = ValidDeck();

        var serverDeck = ValidDeck(id: deck.Id, name: "Server Version");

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

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()
            )).ReturnsAsync([]);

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

        var command = new EditDeckCommand(deck, [], []);

        var exception =
            await Assert.ThrowsAsync<ConflictException<DeckSyncDto?>>(
                () => Handler.Handle(command, CancellationToken.None));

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