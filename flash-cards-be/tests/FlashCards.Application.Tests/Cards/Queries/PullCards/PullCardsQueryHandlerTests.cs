using FlashCards.Application.Cards.Queries.PullCards;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using Moq;

namespace FlashCards.Application.Tests.Cards.Queries.PullCards;

public class PullCardsQueryHandlerTests
{
    private readonly Mock<ICardRepository> _cardRepository = new();
    private readonly Mock<ICardBlockRepository> _blockRepository = new();
    private readonly Mock<IDeckCardRepository> _deckCardRepository = new();

    private PullCardsQueryHandler Handler => new(
        _cardRepository.Object,
        _blockRepository.Object,
        _deckCardRepository.Object);

    [Fact]
    public async Task Should_Return_Cards_With_Blocks_And_DeckCards()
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
            .Setup(x => x.GetCardsAsync(
                It.Is<Guid[]>(ids => ids.SequenceEqual(new[] { cardId })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([card]);

        _blockRepository
            .Setup(x => x.GetCardBlocksAsync(
                It.Is<Guid[]>(ids => ids.SequenceEqual(new[] { cardId })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([block]);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.Is<Guid[]>(deckIds => deckIds.SequenceEqual(new[] { deckId })),
                It.Is<Guid[]>(cardIds => cardIds.SequenceEqual(new[] { cardId })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([deckCard]);

        var query = new PullCardsQuery([cardId], [deckId]);

        var result = await Handler.Handle(query, CancellationToken.None);

        var item = Assert.Single(result);
        Assert.Equal(card, item.Card);
        Assert.Single(item.Blocks);
        Assert.Equal(block, item.Blocks[0]);
        Assert.Single(item.DeckCards);
        Assert.Equal(deckCard, item.DeckCards[0]);
    }

    [Fact]
    public async Task Should_Not_Call_DeckCardRepository_When_No_DeckIds()
    {
        var cardId = Guid.NewGuid();

        var card = new FlashCard
        {
            Id = cardId,
            Name = "Card 1"
        };

        _cardRepository
            .Setup(x => x.GetCardsAsync(It.IsAny<Guid[]>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { card });

        _blockRepository
            .Setup(x => x.GetCardBlocksAsync(It.IsAny<Guid[]>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var query = new PullCardsQuery([cardId], []);

        var result = await Handler.Handle(query, CancellationToken.None);

        var item = Assert.Single(result);
        Assert.Equal(card, item.Card);
        Assert.Empty(item.Blocks);
        Assert.Empty(item.DeckCards);

        _deckCardRepository.Verify(
            x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Should_Return_Multiple_Cards()
    {
        var cardId = Guid.NewGuid();
        var cardId2 = Guid.NewGuid();
        var deckId = Guid.NewGuid();

        var card = new FlashCard
        {
            Id = cardId,
            Name = "Card 1"
        };

        var card2 = new FlashCard
        {
            Id = cardId2,
            Name = "Card 2"
        };

        var block = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = cardId,
            Side = CardSide.Front,
            Type = CardBlockType.Text,
            TextValue = "Question"
        };

        var block2 = new CardBlock
        {
            Id = Guid.NewGuid(),
            CardId = cardId2,
            Side = CardSide.Back,
            Type = CardBlockType.Text,
            TextValue = "Answer"
        };

        var deckCard = new DeckCard
        {
            CardId = cardId,
            DeckId = deckId,
            Difficulty = CardDifficulty.Easy,
            Position = 1
        };

        _cardRepository
            .Setup(x => x.GetCardsAsync(
                It.Is<Guid[]>(ids => ids.SequenceEqual(new[] { cardId, cardId2 })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([card, card2]);

        _blockRepository
            .Setup(x => x.GetCardBlocksAsync(
                It.Is<Guid[]>(ids => ids.SequenceEqual(new[] { cardId, cardId2 })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([block, block2]);

        _deckCardRepository
           .Setup(x => x.GetDeckCardsAsync(
                It.Is<Guid[]>(deckIds => deckIds.SequenceEqual(new[] { deckId })),
                It.Is<Guid[]>(cardIds => cardIds.SequenceEqual(new[] { cardId, cardId2 })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([deckCard]);

        var query = new PullCardsQuery([cardId, cardId2], [deckId]);

        var result = await Handler.Handle(query, CancellationToken.None);

        Assert.Equal(2, result.Count);
        var item = result[0];
        Assert.Equal(card, item.Card);
        Assert.Single(item.Blocks);
        Assert.Equal(block, item.Blocks[0]);
        Assert.Single(item.DeckCards);
        Assert.Equal(deckCard, item.DeckCards[0]);
        var item2 = result[1];
        Assert.Equal(card2, item2.Card);
        Assert.Single(item2.Blocks);
        Assert.Equal(block2, item2.Blocks[0]);
        Assert.Empty(item2.DeckCards);
    }
}