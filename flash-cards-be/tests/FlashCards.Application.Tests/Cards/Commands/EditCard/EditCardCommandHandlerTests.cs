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
    private readonly Mock<ICardBlockRepository> _blockRepository = new();
    private readonly Mock<IDeckCardRepository> _deckCardRepository = new();
    private readonly Mock<ISyncRepository> _syncRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ISyncDataService> _syncDataService = new();

    private EditCardCommandHandler Handler => new(
        _cardRepository.Object,
        _blockRepository.Object,
        _deckCardRepository.Object,
        _syncRepository.Object,
        _syncDataService.Object,
        _unitOfWork.Object);

    private static FlashCard ValidCard(Guid? id = null, string? name = null) => new()
    {
        Id = id ?? Guid.NewGuid(),
        Name = name ?? "Example Card"
    };

    private static DeckCard ValidDeckCard(Guid? cardId = null, Guid? deckId = null, int? position = null, CardDifficulty? difficulty = null) => new()
    {
        CardId = cardId ?? Guid.NewGuid(),
        DeckId = deckId ?? Guid.NewGuid(),
        Position = position ?? 1,
        Difficulty = difficulty ?? CardDifficulty.Easy
    };

    private static CardBlock ValidBlock(Guid? id = null, Guid? cardId = null, CardSide? side = null, CardBlockType? type = null, string? textValue = null) => new()
    {
        Id = id ?? Guid.NewGuid(),
        CardId = cardId ?? Guid.NewGuid(),
        Side = side ?? CardSide.Front,
        Type = type ?? CardBlockType.Text,
        TextValue = textValue ?? "Question"
    };

    [Fact]
    public async Task Should_Edit_Card_And_Add_New_Deck_Card()
    {
        var cardId = Guid.NewGuid();
        var deckId = Guid.NewGuid();

        var card = ValidCard(id: cardId);

        var block = ValidBlock(cardId: cardId);

        var deckCard = ValidDeckCard(cardId: cardId, deckId: deckId);

        _cardRepository
            .Setup(x => x.EditCardAsync(
                card,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(card);

        _blockRepository
            .Setup(x => x.EditCardBlockAsync(
                block,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(block);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.Is<Guid[]>(ids => ids.Length == 0),
                It.Is<Guid[]>(cardIds =>
                    cardIds.Length == 1 &&
                    cardIds[0] == cardId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _deckCardRepository
            .Setup(x => x.AddDeckCardsAsync(
                It.Is<DeckCard[]>(deckCards =>
                    deckCards.Length == 1 &&
                    deckCards[0] == deckCard),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([deckCard]);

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

        var command = new EditCardCommand(card, [block], [deckCard]);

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
        Assert.Equal(card, result.Card);
        Assert.Equal([block], result.Blocks);
        Assert.Equal([deckCard], result.DeckCards);
        Assert.Equal(sequence, result.Sequence);
    }

    [Fact]
    public async Task Should_Edit_Card_Without_Changing_Deck_Cards_When_Both_Are_Empty()
    {
        var cardId = Guid.NewGuid();

        var card = ValidCard(cardId);

        var block = ValidBlock(cardId: cardId);

        _cardRepository
            .Setup(x => x.EditCardAsync(
                card,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(card);

        _blockRepository
            .Setup(x => x.EditCardBlockAsync(
                block,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(block);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.Is<Guid[]>(ids => ids.Length == 0),
                It.Is<Guid[]>(cardIds =>
                    cardIds.Length == 1 &&
                    cardIds[0] == cardId),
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

        var command = new EditCardCommand(card, [block], []);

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
        Assert.Equal(card, result.Card);
        Assert.Equal([block], result.Blocks);
        Assert.Empty(result.DeckCards);
        Assert.Equal(sequence, result.Sequence);
    }

    [Fact]
    public async Task Should_Return_Null_If_Card_Not_Found()
    {
        var cardId = Guid.NewGuid();
        var deckId = Guid.NewGuid();

        var card = ValidCard(id: cardId);

        var block = ValidBlock(cardId: cardId);

        var deckCard = ValidDeckCard(cardId: cardId, deckId: deckId);

        _cardRepository
            .Setup(x => x.EditCardAsync(
                It.Is<FlashCard>(c => c == card),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((FlashCard?)null);

        var command = new EditCardCommand(card, [block], [deckCard]);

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
    public async Task Should_Return_Null_If_Card_Block_Not_Found()
    {
        var cardId = Guid.NewGuid();
        var deckId = Guid.NewGuid();

        var card = ValidCard(id: cardId);

        var block = ValidBlock(cardId: cardId);

        var deckCard = ValidDeckCard(cardId: cardId, deckId: deckId);

        _cardRepository
            .Setup(x => x.EditCardAsync(
                It.Is<FlashCard>(c => c == card),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(card);

        _blockRepository
            .Setup(x => x.EditCardBlockAsync(
                It.Is<CardBlock>(b => b == block),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((CardBlock?)null);

        var command = new EditCardCommand(card, [block], [deckCard]);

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

        var card = ValidCard(id: cardId);

        var existingDeckCard = ValidDeckCard(cardId: cardId, deckId: deckId);
        var requestedDeckCard = ValidDeckCard(cardId: cardId, deckId: deckId, difficulty: CardDifficulty.Hard, position: 3);

        _cardRepository
            .Setup(x => x.EditCardAsync(
                card,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(card);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.Is<Guid[]>(cardIds =>
                    cardIds.Length == 1 &&
                    cardIds[0] == cardId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([existingDeckCard]);

        _deckCardRepository
            .Setup(x => x.EditDeckCardsByCardAsync(
                cardId,
                It.Is<DeckCard[]>(deckCards =>
                    deckCards.Length == 1 &&
                    deckCards[0] == requestedDeckCard),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([requestedDeckCard]);

        _syncRepository
            .Setup(x => x.AddSyncChangeAsync(
                It.IsAny<SyncChange>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var command = new EditCardCommand(
            card,
            [],
            [requestedDeckCard]);

        var result = await Handler.Handle(command, CancellationToken.None);

        _deckCardRepository.Verify(x => x.EditDeckCardsByCardAsync(
            cardId,
            It.Is<DeckCard[]>(deckCards =>
                deckCards.Length == 1 &&
                deckCards[0] == requestedDeckCard),
            It.IsAny<CancellationToken>()),
            Times.Once);

        _deckCardRepository.Verify(x => x.AddDeckCardsAsync(
            It.IsAny<DeckCard[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _deckCardRepository.Verify(x => x.DeleteDeckCardsByCardAsync(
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

        var card = ValidCard(id: cardId);

        var existingDeckCard = ValidDeckCard(cardId: cardId, deckId: deckId);

        _cardRepository
            .Setup(x => x.EditCardAsync(
                card,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(card);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.Is<Guid[]>(cardIds =>
                    cardIds.Length == 1 &&
                    cardIds[0] == cardId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([existingDeckCard]);

        _deckCardRepository
            .Setup(x => x.DeleteDeckCardsByCardAsync(
                cardId,
                It.Is<Guid[]>(deckIds =>
                    deckIds.Length == 1 &&
                    deckIds[0] == deckId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _syncRepository
            .Setup(x => x.AddSyncChangeAsync(
                It.IsAny<SyncChange>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var command = new EditCardCommand(card, [], []);

        var result = await Handler.Handle(command, CancellationToken.None);

        _deckCardRepository.Verify(x => x.DeleteDeckCardsByCardAsync(
            cardId,
            It.Is<Guid[]>(deckIds =>
                deckIds.Length == 1 &&
                deckIds[0] == deckId),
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
        var cardId = Guid.NewGuid();
        var deckCard = ValidDeckCard(cardId: cardId);

        var card = ValidCard(id: cardId);

        _cardRepository
            .Setup(x => x.EditCardAsync(
                card,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(card);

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

        var command = new EditCardCommand(card, [], [deckCard]);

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

        var card = ValidCard(id: cardId);

        var existing = ValidDeckCard(cardId: cardId, deckId: deckId);
        var requested = ValidDeckCard(cardId: cardId, deckId: deckId, difficulty: CardDifficulty.Hard, position: 2);

        _cardRepository
            .Setup(x => x.EditCardAsync(
                card,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(card);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([existing]);

        _deckCardRepository
            .Setup(x => x.EditDeckCardsByCardAsync(
                cardId,
                It.IsAny<DeckCard[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((DeckCard[]?)null);

        var command = new EditCardCommand(card, [], [requested]);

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
        var cardId = Guid.NewGuid();

        var card = ValidCard(id: cardId);

        var existing = ValidDeckCard(cardId: cardId);

        _cardRepository
            .Setup(x => x.EditCardAsync(
                card,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(card);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([existing]);

        _deckCardRepository
            .Setup(x => x.DeleteDeckCardsByCardAsync(
                cardId,
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var command = new EditCardCommand(card, [], []);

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
        var cardId = Guid.NewGuid();

        var card = ValidCard(id: cardId);

        var existing = ValidDeckCard(cardId: cardId);
        var requested = ValidDeckCard(cardId: existing.CardId, deckId: existing.DeckId, difficulty: existing.Difficulty, position: existing.Position);

        _cardRepository
            .Setup(x => x.EditCardAsync(
                card,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(card);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([existing]);

        _syncRepository
            .Setup(x => x.AddSyncChangeAsync(
                It.IsAny<SyncChange>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var command = new EditCardCommand(card, [], [requested]);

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

        Assert.NotNull(result);
        Assert.Equal([requested], result.DeckCards);
    }

    [Fact]
    public async Task Should_Throw_Conflict_With_Server_Data_When_Card_Changed()
    {
        var cardId = Guid.NewGuid();
        var card = ValidCard(id: cardId);

        var serverCard = ValidCard(id: cardId, name: "Server Version");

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

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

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

        var command = new EditCardCommand(card, [], []);

        var exception = await Assert.ThrowsAsync<ConflictException<CardSyncDto>>(
            () => Handler.Handle(command, CancellationToken.None));

        Assert.Equal(
            "The card has changed since it was synchronized.",
            exception.Message);

        Assert.Equal(serverSync, exception.ServerValue);

        _syncDataService.Verify(x => x.GetCardSyncAsync(
            cardId,
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Should_Throw_Conflict_With_Null_Server_Data_When_Card_Was_Deleted()
    {
        var cardId = Guid.NewGuid();
        var card = ValidCard(id: cardId);

        _cardRepository
            .Setup(x => x.EditCardAsync(
                card,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(card);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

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

        var command = new EditCardCommand(card, [], []);

        var exception =
            await Assert.ThrowsAsync<ConflictException<CardSyncDto?>>(
                () => Handler.Handle(command, CancellationToken.None));

        Assert.Equal(
            "The card was deleted since it was synchronized",
            exception.Message);

        Assert.Null(exception.ServerValue);

        _syncDataService.Verify(x => x.GetCardSyncAsync(
            cardId,
            It.IsAny<CancellationToken>()),
            Times.Once);
    }
}