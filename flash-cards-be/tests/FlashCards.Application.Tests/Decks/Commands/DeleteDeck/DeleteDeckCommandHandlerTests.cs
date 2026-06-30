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
        .Setup(x => x.DeleteDecksAsync(
            It.Is<Guid[]>(ids =>
                ids.Length == 1 &&
                ids[0] == deckId),
            It.IsAny<CancellationToken>()))
        .ReturnsAsync([deck]);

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

        var command = new DeleteDeckCommand([deckId]);

        var result = await Handler.Handle(command, CancellationToken.None);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        Assert.Single(result);

        var deletedDeck = result[0];

        Assert.Equal(deck, deletedDeck.Deck);
        Assert.Equal(sequence, deletedDeck.Sequence);
    }

    [Fact]
    public async Task Should_Return_Empty_If_Deck_Not_Found()
    {
        var deckId = Guid.NewGuid();

        _deckRepository
            .Setup(x => x.DeleteDecksAsync(
                It.Is<Guid[]>(ids =>
                    ids.Length == 1 &&
                    ids[0] == deckId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var result = await Handler.Handle(new DeleteDeckCommand([deckId]), CancellationToken.None);

        Assert.Empty(result);

        _syncRepository.Verify(
            x => x.AddSyncChangeAsync(
                It.IsAny<SyncChange>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }
}