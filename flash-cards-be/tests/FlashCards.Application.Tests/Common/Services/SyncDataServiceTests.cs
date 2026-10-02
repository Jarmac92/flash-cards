using FlashCards.Application.Common.Services;
using FlashCards.Application.Interfaces;
using FlashCards.Application.Tests.TestData;
using FlashCards.Domain.Entities;
using Moq;

namespace FlashCards.Application.Tests.Common.Services;

public class SyncDataServiceTests
{
    private readonly Mock<ICardRepository> _cardRepository = new();
    private readonly Mock<ICardBlockRepository> _blockRepository = new();
    private readonly Mock<IDeckRepository> _deckRepository = new();
    private readonly Mock<IDeckCardRepository> _deckCardRepository = new();
    private readonly Mock<IDeckChildRepository> _deckChildRepository = new();
    private readonly SyncDataService _service;

    public SyncDataServiceTests()
    {
        _service = new SyncDataService(
            _cardRepository.Object,
            _blockRepository.Object,
            _deckRepository.Object,
            _deckCardRepository.Object,
            _deckChildRepository.Object);
    }

    [Fact]
    public async Task GetCardSyncAsync_Should_Return_Null_When_Card_Does_Not_Exist()
    {
        var cardId = Guid.NewGuid();

        _cardRepository
            .Setup(x => x.GetCardAsync(cardId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((FlashCard?)null);

        var result = await _service.GetCardSyncAsync(
            cardId,
            CancellationToken.None);

        Assert.Null(result);

        _blockRepository.Verify(
            x => x.GetCardBlocksByCardAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _deckCardRepository.Verify(
            x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetCardSyncAsync_Should_Return_Card_With_Blocks_And_DeckCards()
    {
        var cardId = Guid.NewGuid();
        var deckId = Guid.NewGuid();

        var card = CardFactory.ValidCard(id: cardId);

        var blocks = new List<CardBlock>
        {
            BlockFactory.ValidBlock(cardId: cardId),
            BlockFactory.ValidBlock(cardId: cardId)
        };

        var deckCards = new List<DeckCard>
        {
            DeckCardFactory.ValidDeckCard(cardId: cardId, deckId: deckId)
        };

        _cardRepository
            .Setup(x => x.GetCardAsync(cardId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(card);

        _blockRepository
            .Setup(x => x.GetCardBlocksByCardAsync(
                cardId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(blocks);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.Is<Guid[]>(x => x.Length == 0),
                It.Is<Guid[]>(x =>
                    x.Length == 1 &&
                    x[0] == cardId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deckCards);

        var result = await _service.GetCardSyncAsync(
            cardId,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Same(card, result.Card);

        Assert.Equal(2, result.Blocks.Length);
        Assert.Contains(blocks[0], result.Blocks);
        Assert.Contains(blocks[1], result.Blocks);

        Assert.Single(result.DeckCards);
        Assert.Contains(deckCards[0], result.DeckCards);
    }

    [Fact]
    public async Task GetCardSyncsAsync_Should_Return_Empty_When_No_Cards_Exist()
    {
        var cardIds = new[]
        {
            Guid.NewGuid(),
            Guid.NewGuid()
        };

        _cardRepository
            .Setup(x => x.GetCardsAsync(
                cardIds,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var result = await _service.GetCardSyncsAsync(
            cardIds,
            CancellationToken.None);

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
    }

    [Fact]
    public async Task GetCardSyncsAsync_Should_Group_Blocks_And_DeckCards_By_Card()
    {
        var card1 = CardFactory.ValidCard();
        var card2 = CardFactory.ValidCard();

        var block1 = BlockFactory.ValidBlock(cardId: card1.Id);
        var block2 = BlockFactory.ValidBlock(cardId: card2.Id);
        var block3 = BlockFactory.ValidBlock(cardId: card2.Id);

        var deckCard1 = DeckCardFactory.ValidDeckCard(cardId: card1.Id);
        var deckCard2 = DeckCardFactory.ValidDeckCard(cardId: card2.Id);

        var requestedIds = new[]
        {
            card1.Id,
            card2.Id,
            Guid.NewGuid()
        };

        _cardRepository
            .Setup(x => x.GetCardsAsync(
                requestedIds,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([card1, card2]);

        _blockRepository
            .Setup(x => x.GetCardBlocksAsync(
                It.Is<Guid[]>(ids =>
                    ids.Length == 2 &&
                    ids.Contains(card1.Id) &&
                    ids.Contains(card2.Id)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([block1, block2, block3]);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.Is<Guid[]>(ids => ids.Length == 0),
                It.Is<Guid[]>(ids =>
                    ids.Length == 2 &&
                    ids.Contains(card1.Id) &&
                    ids.Contains(card2.Id)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([deckCard1, deckCard2]);

        var result = await _service.GetCardSyncsAsync(
            requestedIds,
            CancellationToken.None);

        Assert.Equal(2, result.Count);

        var card1Sync = Assert.Single(result, x => x.Card.Id == card1.Id);

        Assert.Same(card1, card1Sync.Card);
        Assert.Single(card1Sync.Blocks);
        Assert.Contains(block1, card1Sync.Blocks);
        Assert.Single(card1Sync.DeckCards);
        Assert.Contains(deckCard1, card1Sync.DeckCards);

        var card2Sync = Assert.Single(result, x => x.Card.Id == card2.Id);

        Assert.Same(card2, card2Sync.Card);
        Assert.Equal(2, card2Sync.Blocks.Length);
        Assert.Contains(block2, card2Sync.Blocks);
        Assert.Contains(block3, card2Sync.Blocks);
        Assert.Single(card2Sync.DeckCards);
        Assert.Contains(deckCard2, card2Sync.DeckCards);
    }

    [Fact]
    public async Task GetDeckSyncAsync_Should_Return_Null_When_Deck_Does_Not_Exist()
    {
        var deckId = Guid.NewGuid();

        _deckRepository
            .Setup(x => x.GetDeckAsync(
                deckId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Deck?)null);

        var result = await _service.GetDeckSyncAsync(
            deckId,
            CancellationToken.None);

        Assert.Null(result);

        _deckCardRepository.Verify(
            x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _deckChildRepository.Verify(
            x => x.GetDeckChildrenAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetDeckSyncAsync_Should_Return_Deck_With_DeckCards_And_Children()
    {
        var deckId = Guid.NewGuid();

        var deck = DeckFactory.ValidDeck();

        var deckCards = new List<DeckCard>
        {
            DeckCardFactory.ValidDeckCard(deckId: deckId),
            DeckCardFactory.ValidDeckCard(deckId: deckId)
        };

        var deckChildren = new List<DeckChild>
        {
            DeckChildFactory.ValidDeckChild(parentDeckId: deckId)
        };

        _deckRepository
            .Setup(x => x.GetDeckAsync(
                deckId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deck);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.Is<Guid[]>(ids =>
                    ids.Length == 1 &&
                    ids[0] == deckId),
                It.Is<Guid[]>(ids => ids.Length == 0),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deckCards);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenAsync(
                deckId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deckChildren);

        var result = await _service.GetDeckSyncAsync(
            deckId,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Same(deck, result.Deck);

        Assert.Equal(2, result.DeckCards.Length);
        Assert.Contains(deckCards[0], result.DeckCards);
        Assert.Contains(deckCards[1], result.DeckCards);

        Assert.Single(result.DeckChildren);
        Assert.Contains(deckChildren[0], result.DeckChildren);
    }

    [Fact]
    public async Task GetDeckSyncsAsync_Should_Return_Empty_When_No_Decks_Exist()
    {
        var deckIds = new[]
        {
            Guid.NewGuid(),
            Guid.NewGuid()
        };

        _deckRepository
            .Setup(x => x.GetDecksAsync(
                deckIds,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var result = await _service.GetDeckSyncsAsync(
            deckIds,
            CancellationToken.None);

        Assert.Empty(result);

        _deckCardRepository.Verify(
            x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _deckChildRepository.Verify(
            x => x.GetDeckChildrenMultipleAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetDeckSyncsAsync_Should_Group_DeckCards_And_Children_By_Deck()
    {
        var deck1 = DeckFactory.ValidDeck();
        var deck2 = DeckFactory.ValidDeck();

        var deckCard1 = DeckCardFactory.ValidDeckCard(deckId: deck1.Id);
        var deckCard2 = DeckCardFactory.ValidDeckCard(deckId: deck2.Id);
        var deckCard3 = DeckCardFactory.ValidDeckCard(deckId: deck2.Id);

        var child1 = DeckChildFactory.ValidDeckChild(parentDeckId: deck1.Id);
        var child2 = DeckChildFactory.ValidDeckChild(parentDeckId: deck2.Id);
        var child3 = DeckChildFactory.ValidDeckChild(parentDeckId: deck2.Id);

        var requestedIds = new[]
        {
            deck1.Id,
            deck2.Id,
            Guid.NewGuid()
        };

        _deckRepository
            .Setup(x => x.GetDecksAsync(
                requestedIds,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([deck1, deck2]);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.Is<Guid[]>(ids =>
                    ids.Length == 2 &&
                    ids.Contains(deck1.Id) &&
                    ids.Contains(deck2.Id)),
                It.Is<Guid[]>(ids => ids.Length == 0),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([deckCard1, deckCard2, deckCard3]);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenMultipleAsync(
                It.Is<Guid[]>(ids =>
                    ids.Length == 2 &&
                    ids.Contains(deck1.Id) &&
                    ids.Contains(deck2.Id)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([child1, child2, child3]);

        var result = await _service.GetDeckSyncsAsync(
            requestedIds,
            CancellationToken.None);

        Assert.Equal(2, result.Count);

        var deck1Sync = Assert.Single(result, x => x.Deck.Id == deck1.Id);

        Assert.Same(deck1, deck1Sync.Deck);
        Assert.Single(deck1Sync.DeckCards);
        Assert.Contains(deckCard1, deck1Sync.DeckCards);
        Assert.Single(deck1Sync.DeckChildren);
        Assert.Contains(child1, deck1Sync.DeckChildren);

        var deck2Sync = Assert.Single(result, x => x.Deck.Id == deck2.Id);

        Assert.Same(deck2, deck2Sync.Deck);
        Assert.Equal(2, deck2Sync.DeckCards.Length);
        Assert.Contains(deckCard2, deck2Sync.DeckCards);
        Assert.Contains(deckCard3, deck2Sync.DeckCards);

        Assert.Equal(2, deck2Sync.DeckChildren.Length);
        Assert.Contains(child2, deck2Sync.DeckChildren);
        Assert.Contains(child3, deck2Sync.DeckChildren);
    }
}