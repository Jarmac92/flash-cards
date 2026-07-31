using FlashCards.Application.Decks.Queries.PullDecks;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using Moq;

namespace FlashCards.Application.Tests.Cards.Queries.PullCards;

public class PullDecksQueryHandlerTests
{
    private readonly Mock<IDeckRepository> _deckRepository = new();
    private readonly Mock<IDeckCardRepository> _deckCardRepository = new();
    private readonly Mock<IDeckChildRepository> _deckChildRepository = new();

    private PullDecksQueryHandler Handler => new(
        _deckRepository.Object,
        _deckCardRepository.Object,
        _deckChildRepository.Object);

    [Fact]
    public async Task Should_Return_Decks()
    {
        var deckId = Guid.NewGuid();
        var deckId2 = Guid.NewGuid();
        var deckId3 = Guid.NewGuid();

        var deck = new Deck
        {
            Id = deckId,
            Name = "Example Deck"
        };

        var deck2 = new Deck
        {
            Id = deckId2,
            Name = "Example Deck 2"
        };

        var deck3 = new Deck
        {
            Id = deckId3,
            Name = "Example Deck List",
            Type = DeckType.DeckList
        };

        var deckCard = new DeckCard
        {
            DeckId = deckId,
            CardId = Guid.NewGuid()
        };

        var deckCard2 = new DeckCard
        {
            DeckId = deckId2,
            CardId = Guid.NewGuid()
        };

        var deckChild = new DeckChild
        {
            ParentDeckId = deckId3,
            ChildDeckId = Guid.NewGuid()
        };

        _deckRepository
            .Setup(x => x.GetDecksAsync(
                It.Is<Guid[]>(ids => ids.SequenceEqual(new[] { deckId, deckId2, deckId3 })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([deck, deck2, deck3]);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.Is<Guid[]>(ids => ids.SequenceEqual(new[] { deckId, deckId2, deckId3 })),
                It.Is<Guid[]>(ids => ids.Length == 0),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([deckCard, deckCard2]);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenMultipleAsync(
                It.Is<Guid[]>(ids => ids.SequenceEqual(new[] {deckId, deckId2, deckId3})),
                It.IsAny<CancellationToken>()
            )).ReturnsAsync([deckChild]);

        var query = new PullDecksQuery([deckId, deckId2, deckId3]);

        var result = await Handler.Handle(query, CancellationToken.None);

        Assert.Equal(3, result.Count);

        var item = result[0];
        Assert.Equal(deck, item.Deck);
        Assert.Single(item.DeckCards);
        Assert.Equal(deckCard, item.DeckCards[0]);
        Assert.Empty(item.DeckChildren);

        var item2 = result[1];
        Assert.Equal(deck2, item2.Deck);
        Assert.Single(item2.DeckCards);
        Assert.Equal(deckCard2, item2.DeckCards[0]);
        Assert.Empty(item2.DeckChildren);

        var item3 = result[2];
        Assert.Equal(deck2, item2.Deck);
        Assert.Empty(item3.DeckCards);
        Assert.Single(item3.DeckChildren);
        Assert.Equal(deckChild, item3.DeckChildren[0]);
    }
}