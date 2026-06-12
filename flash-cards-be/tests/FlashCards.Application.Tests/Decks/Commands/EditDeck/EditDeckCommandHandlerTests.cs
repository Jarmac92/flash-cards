using FlashCards.Application.Decks.Commands.EditDeck;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using Moq;

namespace FlashCards.Application.Tests.Decks.Commands.EditDeck;

public class EditDeckCommandHandlerTests
{
    private readonly Mock<IDeckRepository> _deckRepository = new();
    private readonly Mock<ISyncRepository> _syncRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private EditDeckCommandHandler Handler => new(
        _deckRepository.Object,
        _syncRepository.Object,
        _unitOfWork.Object);

    [Fact]
    public async Task Should_Edit_Deck()
    {
        var deckId = Guid.NewGuid();

        var deck = new Deck
        {
            Id = deckId,
            Name = "Example Deck"
        };

        _deckRepository
            .Setup(x => x.EditDeckAsync(
                It.Is<Deck>(d => d == deck),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deck);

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

        var command = new EditDeckCommand(deck);

        var result = await Handler.Handle(command, CancellationToken.None);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _syncRepository.Verify(x => x.AddSyncChangeAsync(
            It.Is<SyncChange>(change =>
                change.EntityId == deck.Id &&
                change.EntityType == EntityType.Deck &&
                change.Operation == Operation.Update &&
                change.ChangedAt != default),
            It.IsAny<CancellationToken>()),
            Times.Once);

        Assert.NotNull(result);
        Assert.Equal(deck, result.Deck);
        Assert.Equal(10, result.Sequence);
    }

    [Fact]
    public async Task Should_Return_Null_If_Deck_Not_Found()
    {
        var deckId = Guid.NewGuid();

        var deck = new Deck
        {
            Id = deckId,
            Name = "Example Deck"
        };

        _deckRepository
            .Setup(x => x.EditDeckAsync(
                It.Is<Deck>(d => d == deck),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Deck?)null);

        var command = new EditDeckCommand(deck);

        var result = await Handler.Handle(command, CancellationToken.None);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);

        _syncRepository.Verify(x => x.AddSyncChangeAsync(
            It.IsAny<SyncChange>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        Assert.Null(result);
    }
}