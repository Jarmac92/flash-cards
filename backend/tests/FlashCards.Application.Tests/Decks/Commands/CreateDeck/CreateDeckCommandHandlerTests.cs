using FlashCards.Application.Decks.Commands.CreateDeck;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using FlashCards.Testing.TestData;
using Moq;

namespace FlashCards.Application.Tests.Decks.Commands.CreateDeck;

public class CreateDeckCommandHandlerTests
{
    private readonly Mock<IDeckRepository> _deckRepository = new();
    private readonly Mock<ISyncRepository> _syncRepository = new();
    private readonly Mock<IDeckChildRepository> _deckChildRepository = new();
    private readonly Mock<IDeckCardRepository> _deckCardRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private CreateDeckCommandHandler Handler => new(
        _deckRepository.Object,
        _deckCardRepository.Object,
        _deckChildRepository.Object,
        _syncRepository.Object,
        _unitOfWork.Object);

    [Fact]
    public async Task Should_Create_Deck()
    {
        var deckId = Guid.NewGuid();

        var deck = DeckFactory.ValidDeck(id: deckId);
        var deckCard = DeckCardFactory.ValidDeckCard(deckId: deckId);

        DeckCard[] deckCards = [deckCard];

        _deckRepository
            .Setup(x => x.AddDeckAsync(
                It.Is<Deck>(d => d == deck),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deck);

        _deckCardRepository
            .Setup(x => x.AddDeckCardsAsync(
                It.Is<DeckCard[]>(deckCards =>
                    deckCards.Length == 1 &&
                    deckCards[0] == deckCard),
                It.IsAny<CancellationToken>()
            )).ReturnsAsync(deckCards);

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

        var command = new CreateDeckCommand(deck, deckCards, []);

        var result = await Handler.Handle(command, CancellationToken.None);

        _unitOfWork.Verify(
           x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
           Times.Once);

        _syncRepository.Verify(x => x.AddSyncChangeAsync(
            It.Is<SyncChange>(change =>
                change.EntityId == deck.Id &&
                change.EntityType == EntityType.Deck &&
                change.Operation == Operation.Create &&
                change.ChangedAt != default),
            It.IsAny<CancellationToken>()),
            Times.Once);

        Assert.Equal(deck, result.Deck);
        Assert.Equal(10, result.Sequence);
    }

    [Fact]
    public async Task Should_Add_Deck_Children_When_No_Deck_Cards_Are_Provided()
    {
        var deck = DeckFactory.ValidDeck(deckType: DeckType.DeckList);
        var children = new[]
        {
            DeckChildFactory.ValidDeckChild(parentDeckId: deck.Id)
        };

        _deckRepository
            .Setup(x => x.AddDeckAsync(deck, It.IsAny<CancellationToken>()))
            .ReturnsAsync(deck);

        _deckChildRepository
            .Setup(x => x.AddDeckChildrenAsync(
                children,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(children);

        var result = await Handler.Handle(
            new CreateDeckCommand(deck, [], children),
            CancellationToken.None);

        _deckChildRepository.Verify(
            x => x.AddDeckChildrenAsync(
                children,
                It.IsAny<CancellationToken>()),
            Times.Once);

        Assert.Equal(children, result.DeckChildren);
    }
}