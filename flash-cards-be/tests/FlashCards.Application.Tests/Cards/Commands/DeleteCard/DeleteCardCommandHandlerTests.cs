using FlashCards.Application.Cards.Commands.DeleteCard;
using FlashCards.Application.Cards.DTOs;
using FlashCards.Application.Common.DTOs;
using FlashCards.Application.Common.Exceptions;
using FlashCards.Application.Interfaces;
using FlashCards.Application.Tests.TestData;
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
    private readonly Mock<ISyncDataService> _syncDataService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private DeleteCardCommandHandler Handler => new(
        _cardRepository.Object,
        _blockRepository.Object,
        _deckCardRepository.Object,
        _syncRepository.Object,
        _syncDataService.Object,
        _unitOfWork.Object);

    [Fact]
    public async Task Should_Delete_Card()
    {
        var cardId = Guid.NewGuid();
        var deckId = Guid.NewGuid();

        var card = CardFactory.ValidCard(id: cardId);
        var block = BlockFactory.ValidBlock(cardId: cardId);
        var deckCard = DeckCardFactory.ValidDeckCard(deckId: deckId, cardId: cardId);
        var deleteItem = new DeleteItem(cardId, card.Version);

        _cardRepository
        .Setup(x => x.DeleteCardsAsync(
            It.Is<DeleteItem[]>(items =>
                items.Length == 1 &&
                items[0] == deleteItem),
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

        var command = new DeleteCardCommand([deleteItem]);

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
        var deleteItem = new DeleteItem(cardId, 1);

        _cardRepository
            .Setup(x => x.DeleteCardsAsync(
                It.Is<DeleteItem[]>(items =>
                    items.Length == 1 &&
                    items[0] == deleteItem),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var result = await Handler.Handle(new DeleteCardCommand([deleteItem]), CancellationToken.None);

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

        _syncDataService.Verify(
            x => x.GetCardSyncsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Should_Throw_Conflict_Exception_When_Card_Version_Has_Changed()
    {
        var cardId = Guid.NewGuid();

        var card = CardFactory.ValidCard(id: cardId);
        var deleteItem = new DeleteItem(cardId, card.Version);

        _cardRepository
            .Setup(x => x.DeleteCardsAsync(
                It.Is<DeleteItem[]>(items =>
                    items.Length == 1 &&
                    items[0] == deleteItem),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([card]);

        _blockRepository
            .Setup(x => x.GetCardBlocksAsync(
                It.Is<Guid[]>(ids =>
                    ids.Length == 1 &&
                    ids[0] == cardId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.Is<Guid[]>(deckIds => deckIds.Length == 0),
                It.Is<Guid[]>(cardIds =>
                    cardIds.Length == 1 &&
                    cardIds[0] == cardId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _syncRepository
            .Setup(x => x.AddSyncChangeAsync(
                It.IsAny<SyncChange>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyException());

        var serverCard = CardFactory.ValidCard(id: cardId);
        serverCard.Version = card.Version + 1;

        var serverSync = new CardSyncDto
        {
            Card = serverCard,
            Blocks = [],
            DeckCards = []
        };

        _syncDataService
            .Setup(x => x.GetCardSyncsAsync(
                It.Is<Guid[]>(ids =>
                    ids.Length == 1 &&
                    ids[0] == cardId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([serverSync]);

        var command = new DeleteCardCommand([deleteItem]);

        var exception = await Assert.ThrowsAsync<ConflictException<IReadOnlyList<CardSyncDto>>>(
            () => Handler.Handle(command, CancellationToken.None));

        Assert.Equal(
            "One or more cards have changed since they were synchronized.",
            exception.Message);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _syncDataService.Verify(
            x => x.GetCardSyncsAsync(
                It.Is<Guid[]>(ids =>
                    ids.Length == 1 &&
                    ids[0] == cardId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Should_Only_Include_Cards_With_Different_Versions_In_Conflict()
    {
        var card1Id = Guid.NewGuid();
        var card2Id = Guid.NewGuid();

        var card1 = CardFactory.ValidCard(id: card1Id);
        var card2 = CardFactory.ValidCard(id: card2Id);

        var deleteItem1 = new DeleteItem(card1Id, card1.Version);
        var deleteItem2 = new DeleteItem(card2Id, card2.Version);

        _cardRepository
            .Setup(x => x.DeleteCardsAsync(
                It.IsAny<DeleteItem[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([card1, card2]);

        _blockRepository
            .Setup(x => x.GetCardBlocksAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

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
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyException());

        var serverCard1 = CardFactory.ValidCard(id: card1Id);
        serverCard1.Version = card1.Version + 1;

        var serverCard2 = CardFactory.ValidCard(id: card2Id);
        serverCard2.Version = card2.Version;

        var serverSync1 = new CardSyncDto
        {
            Card = serverCard1,
            Blocks = [],
            DeckCards = []
        };

        var serverSync2 = new CardSyncDto
        {
            Card = serverCard2,
            Blocks = [],
            DeckCards = []
        };

        _syncDataService
            .Setup(x => x.GetCardSyncsAsync(
                It.Is<Guid[]>(ids =>
                    ids.Length == 2 &&
                    ids.Contains(card1Id) &&
                    ids.Contains(card2Id)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([serverSync1, serverSync2]);

        var command = new DeleteCardCommand([deleteItem1, deleteItem2]);

        var exception =
            await Assert.ThrowsAsync<ConflictException<IReadOnlyList<CardSyncDto>>>(
                () => Handler.Handle(command, CancellationToken.None));

        Assert.Single(exception.Value);
        Assert.Equal(card1Id, exception.Value[0].Card.Id);
        Assert.Equal(card1.Version + 1, exception.Value[0].Card.Version);
    }
}