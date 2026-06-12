using FlashCards.Application.Decks.Commands.DeleteDeck;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using Moq;

namespace FlashCards.Application.Tests.Decks.Commands.DeleteDeck;

public class DeleteDeckCommandHandlerTests
{
    private readonly Mock<IDeckRepository> _deckRepository = new();
    private readonly Mock<ISyncRepository> _syncRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private DeleteDeckCommandHandler Handler => new(
        _deckRepository.Object,
        _syncRepository.Object,
        _unitOfWork.Object);

    [Fact]
    public async Task Should_Delete_Deck()
    {
        var deckId = Guid.NewGuid();

        var deck = new Deck
        {
            Id = deckId,
            Name = "Example Deck"
        };

        _deckRepository
            .Setup(x => x.DeleteDeckAsync(
                It.Is<Guid>(c => c == deckId),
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

        var command = new DeleteDeckCommand(deck.Id);

        var result = await Handler.Handle(command, CancellationToken.None);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        Assert.NotNull(result);
        Assert.Equal(deck, result.Deck);
        Assert.Equal(10, result.Sequence);
    }

    [Fact]
    public async Task Should_Return_Null_If_Deck_Not_Found()
    {
        var deckId = Guid.NewGuid();

        _deckRepository
            .Setup(x => x.DeleteDeckAsync(
                deckId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Deck?)null);

        var result = await Handler.Handle(new DeleteDeckCommand(deckId), CancellationToken.None);

        Assert.Null(result);

        _syncRepository.Verify(x => x.AddSyncChangeAsync(
            It.IsAny<SyncChange>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }
}