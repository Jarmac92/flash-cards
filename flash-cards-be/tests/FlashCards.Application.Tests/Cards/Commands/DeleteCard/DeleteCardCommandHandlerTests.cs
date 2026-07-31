using FlashCards.Application.Cards.Commands.DeleteCard;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using Moq;

namespace FlashCards.Application.Tests.Cards.Commands.DeleteCard;

public class DeleteCardCommandHandlerTests
{
    private readonly Mock<ICardRepository> _cardRepository = new();
    private readonly Mock<ICardBlockRepository> _blockRepository = new();
    private readonly Mock<IDeckCardRepository> _deckCardRepository = new();
    private readonly Mock<ISyncRepository> _syncRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private DeleteCardCommandHandler Handler => new(
        _cardRepository.Object,
        _blockRepository.Object,
        _deckCardRepository.Object,
        _syncRepository.Object,
        _unitOfWork.Object);

    [Fact]
    public async Task Should_Delete_Card()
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
        .Setup(x => x.DeleteCardsAsync(
            It.Is<Guid[]>(ids =>
                ids.Length == 1 &&
                ids[0] == cardId),
            It.IsAny<CancellationToken>()))
        .ReturnsAsync([card]);

        _blockRepository
        .Setup(x => x.GetCardBlocksAsync(
            It.Is<Guid[]>(ids =>
                ids.Length == 1 &&
                ids[0] == cardId),
            It.IsAny<CancellationToken>()))
        .ReturnsAsync([block]);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.Is<Guid[]>(deckIds =>
                    deckIds.Length == 0),
                It.Is<Guid[]>(cardIds =>
                    cardIds.Length == 1 &&
                    cardIds[0] == cardId),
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

        var command = new DeleteCardCommand([cardId]);

        var result = await Handler.Handle(command, CancellationToken.None);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        Assert.Single(result);

        var deletedCard = result[0];

        Assert.Equal(card, deletedCard.Card);
        Assert.Single(deletedCard.Blocks);
        Assert.Equal(block, deletedCard.Blocks[0]);
        Assert.Single(deletedCard.DeckCards);
        Assert.Equal(deckCard, deletedCard.DeckCards[0]);
        Assert.Equal(sequence, deletedCard.Sequence);
    }

    [Fact]
    public async Task Should_Return_Empty_If_Card_Not_Found()
    {
        var cardId = Guid.NewGuid();

        _cardRepository
            .Setup(x => x.DeleteCardsAsync(
                It.Is<Guid[]>(ids =>
                    ids.Length == 1 &&
                    ids[0] == cardId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var result = await Handler.Handle(new DeleteCardCommand([cardId]), CancellationToken.None);

        Assert.Empty(result);

        _blockRepository.Verify(
            x => x.GetCardBlocksAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _deckCardRepository.Verify(
            x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _syncRepository.Verify(
            x => x.AddSyncChangeAsync(
                It.IsAny<SyncChange>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }
}