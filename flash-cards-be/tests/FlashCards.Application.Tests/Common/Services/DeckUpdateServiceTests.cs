using FlashCards.Application.Common.Exceptions;
using FlashCards.Application.Common.Services;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using Moq;

namespace FlashCards.Application.Tests.Common.Services;

public class DeckUpdateServiceTests
{
    private readonly Mock<IDeckCardRepository> _deckCardRepository = new();
    private readonly Mock<IDeckChildRepository> _deckChildRepository = new();

    private DeckUpdateService Service => new(
        _deckCardRepository.Object,
        _deckChildRepository.Object);

    private static DeckCard ValidDeckCard(
        Guid? cardId = null,
        Guid? deckId = null,
        int? position = null,
        CardDifficulty? difficulty = null) => new()
        {
            CardId = cardId ?? Guid.NewGuid(),
            DeckId = deckId ?? Guid.NewGuid(),
            Position = position ?? 1,
            Difficulty = difficulty ?? CardDifficulty.Easy
        };

    private static DeckChild ValidDeckChild(
        Guid? parentDeckId = null,
        Guid? childDeckId = null) => new()
        {
            ParentDeckId = parentDeckId ?? Guid.NewGuid(),
            ChildDeckId = childDeckId ?? Guid.NewGuid()
        };

    [Fact]
    public async Task Should_Return_Empty_Update_When_Deck_Cards_And_Children_Are_Empty()
    {
        var deckId = Guid.NewGuid();

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.Is<Guid[]>(deckIds =>
                    deckIds.Length == 1 &&
                    deckIds[0] == deckId),
                It.Is<Guid[]>(cardIds =>
                    cardIds.Length == 0),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenAsync(
                deckId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var result = await Service.UpdateDeckEntities(
            deckId,
            [],
            [],
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Empty(result.DeckCards);
        Assert.Empty(result.DeckChildren);

        _deckCardRepository.Verify(x => x.AddDeckCardsAsync(
            It.IsAny<DeckCard[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _deckCardRepository.Verify(x => x.EditDeckCardsByDeckAsync(
            It.IsAny<Guid>(),
            It.IsAny<DeckCard[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _deckCardRepository.Verify(x => x.DeleteDeckCardsByDeckAsync(
            It.IsAny<Guid>(),
            It.IsAny<Guid[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _deckChildRepository.Verify(x => x.AddDeckChildrenAsync(
            It.IsAny<DeckChild[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _deckChildRepository.Verify(x => x.DeleteDeckChildrenAsync(
            It.IsAny<Guid>(),
            It.IsAny<Guid[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Should_Add_New_Deck_Card()
    {
        var deckId = Guid.NewGuid();

        var deckCard = ValidDeckCard(
            deckId: deckId);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _deckCardRepository
            .Setup(x => x.AddDeckCardsAsync(
                It.Is<DeckCard[]>(cards =>
                    cards.Length == 1 &&
                    cards[0] == deckCard),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([deckCard]);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenAsync(
                deckId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var result = await Service.UpdateDeckEntities(
            deckId,
            [deckCard],
            [],
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal([deckCard], result.DeckCards);

        _deckCardRepository.Verify(x => x.AddDeckCardsAsync(
            It.Is<DeckCard[]>(cards =>
                cards.Length == 1 &&
                cards[0] == deckCard),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Should_Edit_Existing_Deck_Card_When_Values_Changed()
    {
        var deckId = Guid.NewGuid();
        var cardId = Guid.NewGuid();

        var existing = ValidDeckCard(
            cardId: cardId,
            deckId: deckId);

        var requested = ValidDeckCard(
            cardId: cardId,
            deckId: deckId,
            position: 3,
            difficulty: CardDifficulty.Hard);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([existing]);

        _deckCardRepository
            .Setup(x => x.EditDeckCardsByDeckAsync(
                deckId,
                It.Is<DeckCard[]>(cards =>
                    cards.Length == 1 &&
                    cards[0] == requested),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([requested]);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenAsync(
                deckId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var result = await Service.UpdateDeckEntities(
            deckId,
            [requested],
            [],
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal([requested], result.DeckCards);

        _deckCardRepository.Verify(x => x.EditDeckCardsByDeckAsync(
            deckId,
            It.Is<DeckCard[]>(cards =>
                cards.Length == 1 &&
                cards[0] == requested),
            It.IsAny<CancellationToken>()),
            Times.Once);

        _deckCardRepository.Verify(x => x.AddDeckCardsAsync(
            It.IsAny<DeckCard[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _deckCardRepository.Verify(x => x.DeleteDeckCardsByDeckAsync(
            It.IsAny<Guid>(),
            It.IsAny<Guid[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Should_Delete_Deck_Card_Missing_From_Request()
    {
        var deckId = Guid.NewGuid();
        var cardId = Guid.NewGuid();

        var existing = ValidDeckCard(
            cardId: cardId,
            deckId: deckId);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([existing]);

        _deckCardRepository
            .Setup(x => x.DeleteDeckCardsByDeckAsync(
                deckId,
                It.Is<Guid[]>(cardIds =>
                    cardIds.Length == 1 &&
                    cardIds[0] == cardId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenAsync(
                deckId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var result = await Service.UpdateDeckEntities(
            deckId,
            [],
            [],
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Empty(result.DeckCards);

        _deckCardRepository.Verify(x => x.DeleteDeckCardsByDeckAsync(
            deckId,
            It.Is<Guid[]>(cardIds =>
                cardIds.Length == 1 &&
                cardIds[0] == cardId),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Should_Not_Edit_Unchanged_Deck_Card()
    {
        var deckId = Guid.NewGuid();
        var cardId = Guid.NewGuid();

        var existing = ValidDeckCard(
            cardId: cardId,
            deckId: deckId,
            position: 2,
            difficulty: CardDifficulty.Hard);

        var requested = ValidDeckCard(
            cardId: cardId,
            deckId: deckId,
            position: existing.Position,
            difficulty: existing.Difficulty);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([existing]);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenAsync(
                deckId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var result = await Service.UpdateDeckEntities(
            deckId,
            [requested],
            [],
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal([requested], result.DeckCards);

        _deckCardRepository.Verify(x => x.AddDeckCardsAsync(
            It.IsAny<DeckCard[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _deckCardRepository.Verify(x => x.EditDeckCardsByDeckAsync(
            It.IsAny<Guid>(),
            It.IsAny<DeckCard[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _deckCardRepository.Verify(x => x.DeleteDeckCardsByDeckAsync(
            It.IsAny<Guid>(),
            It.IsAny<Guid[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Should_Throw_When_Adding_Deck_Cards_Fails()
    {
        var deckId = Guid.NewGuid();
        var deckCard = ValidDeckCard(deckId: deckId);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _deckCardRepository
            .Setup(x => x.AddDeckCardsAsync(
                It.IsAny<DeckCard[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var exception = await Assert.ThrowsAsync<UpdateFailedException>(
            () => Service.UpdateDeckEntities(
                deckId,
                [deckCard],
                [],
                CancellationToken.None));

        Assert.Equal(
            $"Failed to add all deck cards for deck.",
            exception.Message);

        _deckChildRepository.Verify(x => x.GetDeckChildrenAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Should_Throw_When_Editing_Deck_Cards_Fails()
    {
        var cardId = Guid.NewGuid();
        var deckId = Guid.NewGuid();

        var existingDeckCard = ValidDeckCard(
            cardId: cardId,
            deckId: deckId,
            position: 1);

        var requestedDeckCard = ValidDeckCard(
            cardId: cardId,
            deckId: deckId,
            position: 2);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([existingDeckCard]);

        _deckCardRepository
            .Setup(x => x.EditDeckCardsByCardAsync(
                cardId,
                It.IsAny<DeckCard[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var exception = await Assert.ThrowsAsync<UpdateFailedException>(
            () => Service.UpdateDeckEntities(
                cardId,
                [requestedDeckCard],
                [],
                CancellationToken.None));

        Assert.Equal(
            "Failed to update all deck cards for deck.",
            exception.Message);

        _deckCardRepository.Verify(x => x.AddDeckCardsAsync(
                It.IsAny<DeckCard[]>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Should_Throw_When_Deleting_Deck_Cards_Fails()
    {
        var deckId = Guid.NewGuid();
        var deckCard = ValidDeckCard(deckId: deckId);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([deckCard]);

        _deckCardRepository
            .Setup(x => x.DeleteDeckCardsByDeckAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var exception = await Assert.ThrowsAsync<UpdateFailedException>(
            () => Service.UpdateDeckEntities(
                deckId,
                [],
                [],
                CancellationToken.None));

        Assert.Equal(
            $"Failed to delete deck cards for deck.",
            exception.Message);

        _deckChildRepository.Verify(x => x.GetDeckChildrenAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Should_Add_New_Deck_Child()
    {
        var deckId = Guid.NewGuid();

        var deckChild = ValidDeckChild(
            parentDeckId: deckId);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenAsync(
                deckId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _deckChildRepository
            .Setup(x => x.AddDeckChildrenAsync(
                It.Is<DeckChild[]>(children =>
                    children.Length == 1 &&
                    children[0] == deckChild),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([deckChild]);

        var result = await Service.UpdateDeckEntities(
            deckId,
            [],
            [deckChild],
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal([deckChild], result.DeckChildren);

        _deckChildRepository.Verify(x => x.AddDeckChildrenAsync(
            It.Is<DeckChild[]>(children =>
                children.Length == 1 &&
                children[0] == deckChild),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Should_Delete_Deck_Child_Missing_From_Request()
    {
        var deckId = Guid.NewGuid();
        var childId = Guid.NewGuid();

        var existing = ValidDeckChild(
            parentDeckId: deckId,
            childDeckId: childId);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenAsync(
                deckId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([existing]);

        _deckChildRepository
            .Setup(x => x.DeleteDeckChildrenAsync(
                deckId,
                It.Is<Guid[]>(childIds =>
                    childIds.Length == 1 &&
                    childIds[0] == childId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await Service.UpdateDeckEntities(
            deckId,
            [],
            [],
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Empty(result.DeckChildren);

        _deckChildRepository.Verify(x => x.DeleteDeckChildrenAsync(
            deckId,
            It.Is<Guid[]>(childIds =>
                childIds.Length == 1 &&
                childIds[0] == childId),
            It.IsAny<CancellationToken>()),
            Times.Once);

        _deckChildRepository.Verify(x => x.AddDeckChildrenAsync(
            It.IsAny<DeckChild[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Should_Not_Change_Unchanged_Deck_Child()
    {
        var deckId = Guid.NewGuid();
        var childId = Guid.NewGuid();

        var existing = ValidDeckChild(
            parentDeckId: deckId,
            childDeckId: childId);

        var requested = ValidDeckChild(
            parentDeckId: deckId,
            childDeckId: childId);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenAsync(
                deckId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([existing]);

        var result = await Service.UpdateDeckEntities(
            deckId,
            [],
            [requested],
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal([requested], result.DeckChildren);

        _deckChildRepository.Verify(x => x.AddDeckChildrenAsync(
            It.IsAny<DeckChild[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _deckChildRepository.Verify(x => x.DeleteDeckChildrenAsync(
            It.IsAny<Guid>(),
            It.IsAny<Guid[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Should_Throw_When_Adding_Deck_Children_Fails()
    {
        var deckId = Guid.NewGuid();
        var deckChild = ValidDeckChild(parentDeckId: deckId);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _deckChildRepository
            .Setup(x => x.AddDeckChildrenAsync(
                It.IsAny<DeckChild[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var exception = await Assert.ThrowsAsync<UpdateFailedException>(
            () => Service.UpdateDeckEntities(
                deckId,
                [],
                [deckChild],
                CancellationToken.None));

        Assert.Equal(
            "Failed to add all deck children for deck.",
            exception.Message);
    }

    [Fact]
    public async Task Should_Throw_When_Deleting_Deck_Children_Fails()
    {
        var deckId = Guid.NewGuid();
        var deckChild = ValidDeckChild(parentDeckId: deckId);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([deckChild]);

        _deckChildRepository
            .Setup(x => x.DeleteDeckChildrenAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var exception = await Assert.ThrowsAsync<UpdateFailedException>(
            () => Service.UpdateDeckEntities(
                deckId,
                [],
                [],
                CancellationToken.None));

        Assert.Equal(
            $"Failed to delete deck children for deck.",
            exception.Message);
    }

    [Fact]
    public async Task Should_Add_Edit_And_Delete_Deck_Cards_In_Same_Update()
    {
        var deckId = Guid.NewGuid();

        var unchangedCardId = Guid.NewGuid();
        var editedCardId = Guid.NewGuid();
        var deletedCardId = Guid.NewGuid();
        var addedCardId = Guid.NewGuid();

        var unchangedExisting = ValidDeckCard(
            cardId: unchangedCardId,
            deckId: deckId,
            position: 1,
            difficulty: CardDifficulty.Easy);

        var unchangedRequested = ValidDeckCard(
            cardId: unchangedCardId,
            deckId: deckId,
            position: 1,
            difficulty: CardDifficulty.Easy);

        var editedExisting = ValidDeckCard(
            cardId: editedCardId,
            deckId: deckId,
            position: 2,
            difficulty: CardDifficulty.Easy);

        var editedRequested = ValidDeckCard(
            cardId: editedCardId,
            deckId: deckId,
            position: 4,
            difficulty: CardDifficulty.Hard);

        var deleted = ValidDeckCard(
            cardId: deletedCardId,
            deckId: deckId);

        var added = ValidDeckCard(
            cardId: addedCardId,
            deckId: deckId);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                unchangedExisting,
                editedExisting,
                deleted
            ]);

        _deckCardRepository
            .Setup(x => x.DeleteDeckCardsByDeckAsync(
                deckId,
                It.Is<Guid[]>(cardIds =>
                    cardIds.Length == 1 &&
                    cardIds[0] == deletedCardId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _deckCardRepository
            .Setup(x => x.AddDeckCardsAsync(
                It.Is<DeckCard[]>(cards =>
                    cards.Length == 1 &&
                    cards[0] == added),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([added]);

        _deckCardRepository
            .Setup(x => x.EditDeckCardsByDeckAsync(
                deckId,
                It.Is<DeckCard[]>(cards =>
                    cards.Length == 1 &&
                    cards[0] == editedRequested),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([editedRequested]);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenAsync(
                deckId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        DeckCard[] requested =
        [
            unchangedRequested,
            editedRequested,
            added
        ];

        var result = await Service.UpdateDeckEntities(
            deckId,
            requested,
            [],
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(requested, result.DeckCards);

        _deckCardRepository.Verify(x => x.DeleteDeckCardsByDeckAsync(
            deckId,
            It.Is<Guid[]>(cardIds =>
                cardIds.Length == 1 &&
                cardIds[0] == deletedCardId),
            It.IsAny<CancellationToken>()),
            Times.Once);

        _deckCardRepository.Verify(x => x.AddDeckCardsAsync(
            It.Is<DeckCard[]>(cards =>
                cards.Length == 1 &&
                cards[0] == added),
            It.IsAny<CancellationToken>()),
            Times.Once);

        _deckCardRepository.Verify(x => x.EditDeckCardsByDeckAsync(
            deckId,
            It.Is<DeckCard[]>(cards =>
                cards.Length == 1 &&
                cards[0] == editedRequested),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Should_Add_And_Delete_Deck_Children_In_Same_Update()
    {
        var deckId = Guid.NewGuid();

        var unchangedChildId = Guid.NewGuid();
        var deletedChildId = Guid.NewGuid();
        var addedChildId = Guid.NewGuid();

        var unchangedExisting = ValidDeckChild(
            parentDeckId: deckId,
            childDeckId: unchangedChildId);

        var unchangedRequested = ValidDeckChild(
            parentDeckId: deckId,
            childDeckId: unchangedChildId);

        var deleted = ValidDeckChild(
            parentDeckId: deckId,
            childDeckId: deletedChildId);

        var added = ValidDeckChild(
            parentDeckId: deckId,
            childDeckId: addedChildId);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _deckChildRepository
            .Setup(x => x.GetDeckChildrenAsync(
                deckId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                unchangedExisting,
                deleted
            ]);

        _deckChildRepository
            .Setup(x => x.DeleteDeckChildrenAsync(
                deckId,
                It.Is<Guid[]>(childIds =>
                    childIds.Length == 1 &&
                    childIds[0] == deletedChildId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _deckChildRepository
            .Setup(x => x.AddDeckChildrenAsync(
                It.Is<DeckChild[]>(children =>
                    children.Length == 1 &&
                    children[0] == added),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([added]);

        DeckChild[] requested =
        [
            unchangedRequested,
            added
        ];

        var result = await Service.UpdateDeckEntities(
            deckId,
            [],
            requested,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(requested, result.DeckChildren);

        _deckChildRepository.Verify(x => x.DeleteDeckChildrenAsync(
            deckId,
            It.Is<Guid[]>(childIds =>
                childIds.Length == 1 &&
                childIds[0] == deletedChildId),
            It.IsAny<CancellationToken>()),
            Times.Once);

        _deckChildRepository.Verify(x => x.AddDeckChildrenAsync(
            It.Is<DeckChild[]>(children =>
                children.Length == 1 &&
                children[0] == added),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }
}