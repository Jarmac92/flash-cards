using FlashCards.Application.Decks.Queries.PullDecks;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using Moq;

namespace FlashCards.Application.Tests.Cards.Queries.PullCards;

public class PullDecksQueryHandlerTests
{
    private readonly Mock<IDeckRepository> _deckRepository = new();

    private PullDecksQueryHandler Handler => new(
        _deckRepository.Object);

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

        _deckRepository
            .Setup(x => x.GetDecksAsync(
                It.Is<Guid[]>(ids => ids.SequenceEqual(new[] { deckId, deckId2 })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([deck, deck2]);

        var query = new PullDecksQuery([deckId, deckId2]);

        var result = await Handler.Handle(query, CancellationToken.None);

        Assert.Equal(2, result.Count);
        var item = result[0];
        Assert.Equal(deck, item.Deck);
        var item2 = result[1];
        Assert.Equal(deck2, item2.Deck);
    }
}