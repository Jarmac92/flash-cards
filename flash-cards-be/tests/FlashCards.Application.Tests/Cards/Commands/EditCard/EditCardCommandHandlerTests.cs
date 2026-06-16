using FlashCards.Application.Cards.Commands.EditCard;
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

    private EditCardCommandHandler Handler => new(
        _cardRepository.Object,
        _blockRepository.Object,
        _deckCardRepository.Object,
        _syncRepository.Object,
        _unitOfWork.Object);

    [Fact]
    public async Task Should_Edit_Card_With_Blocks_And_Deck_Cards()
    {
        var cardId = Guid.NewGuid();
        var deckId = Guid.NewGuid();

        var card = new FlashCard
        {
            Id = cardId,
            Name = "Card 1"
        };

        var block = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = cardId,
            Side = CardSide.Front,
            Type = CardBlockType.Text,
            TextValue = "Question"
        };

        var deckCard = new DeckCard
        {
            CardId = cardId,
            DeckId = deckId,
            Difficulty = CardDifficulty.Easy,
            Position = 1
        };

        _cardRepository
            .Setup(x => x.EditCardAsync(
                It.Is<FlashCard>(c => c == card),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(card);

        _blockRepository
            .Setup(x => x.EditCardBlockAsync(
                It.Is<CardBlock>(b => b == block),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(block);

        _deckCardRepository
            .Setup(x => x.EditDeckCardsAsync(
                It.Is<DeckCard[]>(deckCards =>
                    deckCards.Length == 1 &&
                    deckCards[0] == deckCard),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([deckCard]);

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

        var command = new EditCardCommand(card, [block], [deckCard]);

        var result = await Handler.Handle(command, CancellationToken.None);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _syncRepository.Verify(x => x.AddSyncChangeAsync(
            It.Is<SyncChange>(change =>
                change.EntityId == card.Id &&
                change.EntityType == EntityType.FlashCard &&
                change.Operation == Operation.Update &&
                change.ChangedAt != default),
            It.IsAny<CancellationToken>()),
            Times.Once);

        Assert.NotNull(result);
        Assert.Equal(card, result.Card);
        Assert.Single(result.Blocks);
        Assert.Equal(block, result.Blocks[0]);
        Assert.Single(result.DeckCards);
        Assert.Equal(deckCard, result.DeckCards[0]);
        Assert.Equal(10, result.Sequence);
    }

    [Fact]
    public async Task Should_Edit_Card_Without_Deck_Cards()
    {
        var cardId = Guid.NewGuid();

        var card = new FlashCard
        {
            Id = cardId,
            Name = "Card 1"
        };

        var block = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = cardId,
            Side = CardSide.Front,
            Type = CardBlockType.Text,
            TextValue = "Question"
        };

        _cardRepository
            .Setup(x => x.EditCardAsync(
                It.Is<FlashCard>(c => c == card),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(card);

        _blockRepository
            .Setup(x => x.EditCardBlockAsync(
                It.Is<CardBlock>(b => b == block),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(block);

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

        var command = new EditCardCommand(card, [block], []);

        var result = await Handler.Handle(command, CancellationToken.None);

        _deckCardRepository.Verify(
            x => x.EditDeckCardsAsync(
                It.IsAny<DeckCard[]>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);

        _syncRepository.Verify(x => x.AddSyncChangeAsync(
            It.Is<SyncChange>(change =>
                change.EntityId == card.Id &&
                change.EntityType == EntityType.FlashCard &&
                change.Operation == Operation.Update &&
                change.ChangedAt != default),
            It.IsAny<CancellationToken>()),
            Times.Once);

        Assert.NotNull(result);
        Assert.Equal(card, result.Card);
        Assert.Single(result.Blocks);
        Assert.Equal(block, result.Blocks[0]);
        Assert.Empty(result.DeckCards);
        Assert.Equal(10, result.Sequence);
    }

    [Fact]
    public async Task Should_Return_Null_If_Card_Not_Found()
    {
        var cardId = Guid.NewGuid();
        var deckId = Guid.NewGuid();

        var card = new FlashCard
        {
            Id = cardId,
            Name = "Card 1"
        };

        var block = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = cardId,
            Side = CardSide.Front,
            Type = CardBlockType.Text,
            TextValue = "Question"
        };

        var deckCard = new DeckCard
        {
            CardId = cardId,
            DeckId = deckId,
            Difficulty = CardDifficulty.Easy,
            Position = 1
        };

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

        var card = new FlashCard
        {
            Id = cardId,
            Name = "Card 1"
        };

        var block = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = cardId,
            Side = CardSide.Front,
            Type = CardBlockType.Text,
            TextValue = "Question"
        };

        var deckCard = new DeckCard
        {
            CardId = cardId,
            DeckId = deckId,
            Difficulty = CardDifficulty.Easy,
            Position = 1
        };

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
    public async Task Should_Return_Null_If_Deck_Card_Not_Found()
    {
        var cardId = Guid.NewGuid();
        var deckId = Guid.NewGuid();

        var card = new FlashCard
        {
            Id = cardId,
            Name = "Card 1"
        };

        var block = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = cardId,
            Side = CardSide.Front,
            Type = CardBlockType.Text,
            TextValue = "Question"
        };

        var deckCard = new DeckCard
        {
            CardId = cardId,
            DeckId = deckId,
            Difficulty = CardDifficulty.Easy,
            Position = 1
        };

        _cardRepository
            .Setup(x => x.EditCardAsync(
                It.Is<FlashCard>(c => c == card),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(card);

        _blockRepository
            .Setup(x => x.EditCardBlockAsync(
                It.Is<CardBlock>(b => b == block),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(block);

        _deckCardRepository
            .Setup(x => x.EditDeckCardsAsync(
                It.Is<DeckCard[]>(deckCards =>
                    deckCards.Length == 1 &&
                    deckCards[0] == deckCard),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((DeckCard[]?)null);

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
}