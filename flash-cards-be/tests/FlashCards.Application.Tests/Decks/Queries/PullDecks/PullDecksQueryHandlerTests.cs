using FlashCards.Application.Decks.Queries.PullDecks;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using Moq;

namespace FlashCards.Application.Tests.Cards.Queries.PullCards;

public class PullDecksQueryHandlerTests
{
    private readonly Mock<IDeckRepository> _deckRepository = new();
    private readonly Mock<IDeckCardRepository> _deckCardRepository = new();

    private PullDecksQueryHandler Handler => new(
        _deckRepository.Object,
        _deckCardRepository.Object);

    [Fact]
    public async Task Should_Return_Decks()
    {
        var deckId = Guid.NewGuid();
        var deckId2 = Guid.NewGuid();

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

        _deckRepository
            .Setup(x => x.GetDecksAsync(
                It.Is<Guid[]>(ids => ids.SequenceEqual(new[] { deckId, deckId2 })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([deck, deck2]);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.Is<Guid[]>(ids => ids.SequenceEqual(new[] { deckId, deckId2 })),
                It.Is<Guid[]>(ids => ids.Length == 0),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([deckCard, deckCard2]);

        var query = new PullDecksQuery([deckId, deckId2]);

        var result = await Handler.Handle(query, CancellationToken.None);

        Assert.Equal(2, result.Count);

        var item = result[0];
        Assert.Equal(deck, item.Deck);
        Assert.Single(item.DeckCards);
        Assert.Equal(deckCard, item.DeckCards[0]);

        var item2 = result[1];
        Assert.Equal(deck2, item2.Deck);
        Assert.Single(item2.DeckCards);
        Assert.Equal(deckCard2, item2.DeckCards[0]);
    }
}