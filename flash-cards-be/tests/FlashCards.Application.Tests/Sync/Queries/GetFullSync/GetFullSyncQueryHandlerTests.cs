using FlashCards.Application.Interfaces;
using FlashCards.Application.Sync.Queries.GetFullSync;
using FlashCards.Application.Tests.TestData;
using Moq;

namespace FlashCards.Application.Tests.Sync.Queries.GetFullSync;

public class GetFullSyncQueryHandlerTests
{
    private readonly Mock<ICardRepository> _cardRepository = new();
    private readonly Mock<ICardBlockRepository> _blockRepository = new();
    private readonly Mock<IDeckRepository> _deckRepository = new();
    private readonly Mock<IDeckCardRepository> _deckCardRepository = new();
    private readonly Mock<IDeckChildRepository> _deckChildRepository = new();
    private readonly Mock<IProgressRepository> _progressRepository = new();
    private readonly Mock<ISyncRepository> _syncRepository = new();

    private GetFullSyncQueryHandler Handler => new(
        _cardRepository.Object,
        _blockRepository.Object,
        _deckRepository.Object,
        _deckCardRepository.Object,
        _deckChildRepository.Object,
        _progressRepository.Object,
        _syncRepository.Object
    );

    [Fact]
    public async Task Should_Get_Full_Sync()
    {
        var card = CardFactory.ValidCard();
        var block = BlockFactory.ValidBlock();
        var deck = DeckFactory.ValidDeck();
        var deckCard = DeckCardFactory.ValidDeckCard();
        var deckChild = DeckChildFactory.ValidDeckChild();
        var progress = ProgressFactory.ValidProgress();

        _cardRepository
            .Setup(x => x.GetAllCardsAsync(
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([card]);

        _blockRepository
            .Setup(x => x.GetAllBlocksAsync(
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([block]);

        _deckRepository
            .Setup(x => x.GetAllDecksAsync(
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([deck]);

        _deckCardRepository
            .Setup(x => x.GetAllDeckCardsAsync(
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([deckCard]);

        _deckChildRepository
            .Setup(x => x.GetAllDeckChildrenAsync(
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([deckChild]);

        _progressRepository
            .Setup(x => x.GetAllCardProgressAsync(
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([progress]);

        _syncRepository
            .Setup(x => x.GetLatestSequenceAsync(
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(5);

        var query = new GetFullSyncQuery();

        var result = await Handler.Handle(query, CancellationToken.None);

        Assert.Single(result.Cards);
        Assert.Equal(card.Id, result.Cards[0].Id);

        Assert.Single(result.Blocks);
        Assert.Equal(block.Id, result.Blocks[0].Id);

        Assert.Single(result.Decks);
        Assert.Equal(deck.Id, result.Decks[0].Id);

        Assert.Single(result.DeckCards);
        Assert.Equal(deckCard.CardId, result.DeckCards[0].CardId);

        Assert.Single(result.DeckChildren);
        Assert.Equal(deckChild.ParentDeckId, result.DeckChildren[0].ParentDeckId);

        Assert.Single(result.CardProgresses);
        Assert.Equal(progress.Id, result.CardProgresses[0].Id);
        Assert.Equal(5, result.Sequence);
    }
}