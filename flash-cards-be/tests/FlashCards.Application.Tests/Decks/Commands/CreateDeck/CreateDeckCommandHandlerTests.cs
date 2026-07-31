using FlashCards.Application.Decks.Commands.CreateDeck;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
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

        var deck = new Deck
        {
            Id = deckId,
            Name = "Example Deck"
        };

        var deckCard = new DeckCard
        {
            DeckId = deck.Id,
            CardId = Guid.NewGuid(),
            Position = 1,
            Difficulty = CardDifficulty.Easy
        };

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
}