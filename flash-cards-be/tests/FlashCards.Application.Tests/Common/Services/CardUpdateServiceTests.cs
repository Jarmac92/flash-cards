using FlashCards.Application.Cards.Commands.EditCard;
using FlashCards.Application.Cards.DTOs;
using FlashCards.Application.Common.Exceptions;
using FlashCards.Application.Common.Services;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using Moq;

namespace FlashCards.Application.Tests.Cards.Commands.EditCard;

public class CardUpdateServiceTests
{
    private readonly Mock<ICardBlockRepository> _blockRepository = new();
    private readonly Mock<IDeckCardRepository> _deckCardRepository = new();

    private CardUpdateService Service => new(
        _blockRepository.Object,
        _deckCardRepository.Object);

    private static CardBlock ValidBlock(
        Guid? id = null,
        Guid? cardId = null,
        CardSide? side = null,
        CardBlockType? type = null,
        string? textValue = null) => new()
    {
        Id = id ?? Guid.NewGuid(),
        CardId = cardId ?? Guid.NewGuid(),
        Side = side ?? CardSide.Front,
        Type = type ?? CardBlockType.Text,
        TextValue = textValue ?? "Question"
    };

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

    [Fact]
    public async Task Should_Update_Blocks()
    {
        var cardId = Guid.NewGuid();
        var block = ValidBlock(cardId: cardId);

        _blockRepository
            .Setup(x => x.EditCardBlockAsync(
                block,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(block);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.Is<Guid[]>(cardIds =>
                    cardIds.Length == 1 &&
                    cardIds[0] == cardId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var result = await Service.UpdateCardEntities(
            cardId,
            [block],
            [],
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal([block], result.Blocks);
        Assert.Empty(result.DeckCards);

        _blockRepository.Verify(x => x.EditCardBlockAsync(
            block,
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Should_Return_Null_When_Block_Update_Fails()
    {
        var cardId = Guid.NewGuid();
        var block = ValidBlock(cardId: cardId);

        _blockRepository
            .Setup(x => x.EditCardBlockAsync(
                block,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((CardBlock?)null);

        var result = await Service.UpdateCardEntities(
            cardId,
            [block],
            [],
            CancellationToken.None);

        Assert.Null(result);

        _deckCardRepository.Verify(x => x.GetDeckCardsAsync(
            It.IsAny<Guid[]>(),
            It.IsAny<Guid[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Should_Add_New_Deck_Card()
    {
        var cardId = Guid.NewGuid();
        var deckId = Guid.NewGuid();

        var deckCard = ValidDeckCard(
            cardId: cardId,
            deckId: deckId);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.Is<Guid[]>(cardIds =>
                    cardIds.Length == 1 &&
                    cardIds[0] == cardId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _deckCardRepository
            .Setup(x => x.AddDeckCardsAsync(
                It.Is<DeckCard[]>(deckCards =>
                    deckCards.Length == 1 &&
                    deckCards[0] == deckCard),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([deckCard]);

        var result = await Service.UpdateCardEntities(
            cardId,
            [],
            [deckCard],
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal([deckCard], result.DeckCards);

        _deckCardRepository.Verify(x => x.AddDeckCardsAsync(
            It.Is<DeckCard[]>(deckCards =>
                deckCards.Length == 1 &&
                deckCards[0] == deckCard),
            It.IsAny<CancellationToken>()),
            Times.Once);

        _deckCardRepository.Verify(x => x.EditDeckCardsByCardAsync(
            It.IsAny<Guid>(),
            It.IsAny<DeckCard[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _deckCardRepository.Verify(x => x.DeleteDeckCardsByCardAsync(
            It.IsAny<Guid>(),
            It.IsAny<Guid[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Should_Edit_Existing_Deck_Card_When_Values_Changed()
    {
        var cardId = Guid.NewGuid();
        var deckId = Guid.NewGuid();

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
            .Setup(x => x.EditDeckCardsByCardAsync(
                cardId,
                It.Is<DeckCard[]>(deckCards =>
                    deckCards.Length == 1 &&
                    deckCards[0] == requested),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([requested]);

        var result = await Service.UpdateCardEntities(
            cardId,
            [],
            [requested],
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal([requested], result.DeckCards);

        _deckCardRepository.Verify(x => x.EditDeckCardsByCardAsync(
            cardId,
            It.Is<DeckCard[]>(deckCards =>
                deckCards.Length == 1 &&
                deckCards[0] == requested),
            It.IsAny<CancellationToken>()),
            Times.Once);

        _deckCardRepository.Verify(x => x.AddDeckCardsAsync(
            It.IsAny<DeckCard[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _deckCardRepository.Verify(x => x.DeleteDeckCardsByCardAsync(
            It.IsAny<Guid>(),
            It.IsAny<Guid[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Should_Delete_Deck_Card_Missing_From_Request()
    {
        var cardId = Guid.NewGuid();
        var deckId = Guid.NewGuid();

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
            .Setup(x => x.DeleteDeckCardsByCardAsync(
                cardId,
                It.Is<Guid[]>(deckIds =>
                    deckIds.Length == 1 &&
                    deckIds[0] == deckId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await Service.UpdateCardEntities(
            cardId,
            [],
            [],
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Empty(result.DeckCards);

        _deckCardRepository.Verify(x => x.DeleteDeckCardsByCardAsync(
            cardId,
            It.Is<Guid[]>(deckIds =>
                deckIds.Length == 1 &&
                deckIds[0] == deckId),
            It.IsAny<CancellationToken>()),
            Times.Once);

        _deckCardRepository.Verify(x => x.AddDeckCardsAsync(
            It.IsAny<DeckCard[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _deckCardRepository.Verify(x => x.EditDeckCardsByCardAsync(
            It.IsAny<Guid>(),
            It.IsAny<DeckCard[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Should_Not_Edit_Unchanged_Deck_Card()
    {
        var cardId = Guid.NewGuid();
        var deckId = Guid.NewGuid();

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

        var result = await Service.UpdateCardEntities(
            cardId,
            [],
            [requested],
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal([requested], result.DeckCards);

        _deckCardRepository.Verify(x => x.AddDeckCardsAsync(
            It.IsAny<DeckCard[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _deckCardRepository.Verify(x => x.EditDeckCardsByCardAsync(
            It.IsAny<Guid>(),
            It.IsAny<DeckCard[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _deckCardRepository.Verify(x => x.DeleteDeckCardsByCardAsync(
            It.IsAny<Guid>(),
            It.IsAny<Guid[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Should_Return_Null_When_Adding_Deck_Cards_Fails()
    {
        var cardId = Guid.NewGuid();
        var deckCard = ValidDeckCard(cardId: cardId);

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

        var result = await Service.UpdateCardEntities(
            cardId,
            [],
            [deckCard],
            CancellationToken.None);

        Assert.Null(result);

        _deckCardRepository.Verify(x => x.AddDeckCardsAsync(
            It.Is<DeckCard[]>(deckCards =>
                deckCards.Length == 1 &&
                deckCards[0] == deckCard),
            It.IsAny<CancellationToken>()),
            Times.Once);

        _deckCardRepository.Verify(x => x.EditDeckCardsByCardAsync(
            It.IsAny<Guid>(),
            It.IsAny<DeckCard[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Should_Return_Null_When_Editing_Deck_Cards_Fails()
    {
        var cardId = Guid.NewGuid();
        var deckId = Guid.NewGuid();

        var existing = ValidDeckCard(
            cardId: cardId,
            deckId: deckId);

        var requested = ValidDeckCard(
            cardId: cardId,
            deckId: deckId,
            position: 2,
            difficulty: CardDifficulty.Hard);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([existing]);

        _deckCardRepository
            .Setup(x => x.EditDeckCardsByCardAsync(
                cardId,
                It.IsAny<DeckCard[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((DeckCard[]?)null);

        var result = await Service.UpdateCardEntities(
            cardId,
            [],
            [requested],
            CancellationToken.None);

        Assert.Null(result);

        _deckCardRepository.Verify(x => x.EditDeckCardsByCardAsync(
            cardId,
            It.Is<DeckCard[]>(deckCards =>
                deckCards.Length == 1 &&
                deckCards[0] == requested),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Should_Return_Null_When_Deleting_Deck_Cards_Fails()
    {
        var cardId = Guid.NewGuid();
        var existing = ValidDeckCard(cardId: cardId);

        _deckCardRepository
            .Setup(x => x.GetDeckCardsAsync(
                It.IsAny<Guid[]>(),
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([existing]);

        _deckCardRepository
            .Setup(x => x.DeleteDeckCardsByCardAsync(
                cardId,
                It.IsAny<Guid[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await Service.UpdateCardEntities(
            cardId,
            [],
            [],
            CancellationToken.None);

        Assert.Null(result);

        _deckCardRepository.Verify(x => x.DeleteDeckCardsByCardAsync(
            cardId,
            It.Is<Guid[]>(deckIds =>
                deckIds.Length == 1 &&
                deckIds[0] == existing.DeckId),
            It.IsAny<CancellationToken>()),
            Times.Once);

        _deckCardRepository.Verify(x => x.AddDeckCardsAsync(
            It.IsAny<DeckCard[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);

        _deckCardRepository.Verify(x => x.EditDeckCardsByCardAsync(
            It.IsAny<Guid>(),
            It.IsAny<DeckCard[]>(),
            It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Should_Add_Edit_And_Delete_Deck_Cards_In_Same_Update()
    {
        var cardId = Guid.NewGuid();

        var unchangedDeckId = Guid.NewGuid();
        var editedDeckId = Guid.NewGuid();
        var deletedDeckId = Guid.NewGuid();
        var addedDeckId = Guid.NewGuid();

        var unchangedExisting = ValidDeckCard(
            cardId: cardId,
            deckId: unchangedDeckId,
            position: 1,
            difficulty: CardDifficulty.Easy);

        var unchangedRequested = ValidDeckCard(
            cardId: cardId,
            deckId: unchangedDeckId,
            position: 1,
            difficulty: CardDifficulty.Easy);

        var editedExisting = ValidDeckCard(
            cardId: cardId,
            deckId: editedDeckId,
            position: 2,
            difficulty: CardDifficulty.Easy);

        var editedRequested = ValidDeckCard(
            cardId: cardId,
            deckId: editedDeckId,
            position: 4,
            difficulty: CardDifficulty.Hard);

        var deleted = ValidDeckCard(
            cardId: cardId,
            deckId: deletedDeckId);

        var added = ValidDeckCard(
            cardId: cardId,
            deckId: addedDeckId);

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
            .Setup(x => x.DeleteDeckCardsByCardAsync(
                cardId,
                It.Is<Guid[]>(deckIds =>
                    deckIds.Length == 1 &&
                    deckIds[0] == deletedDeckId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _deckCardRepository
            .Setup(x => x.AddDeckCardsAsync(
                It.Is<DeckCard[]>(deckCards =>
                    deckCards.Length == 1 &&
                    deckCards[0] == added),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([added]);

        _deckCardRepository
            .Setup(x => x.EditDeckCardsByCardAsync(
                cardId,
                It.Is<DeckCard[]>(deckCards =>
                    deckCards.Length == 1 &&
                    deckCards[0] == editedRequested),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([editedRequested]);

        DeckCard[] requested =
        [
            unchangedRequested,
            editedRequested,
            added
        ];

        var result = await Service.UpdateCardEntities(
            cardId,
            [],
            requested,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(requested, result.DeckCards);

        _deckCardRepository.Verify(x => x.DeleteDeckCardsByCardAsync(
            cardId,
            It.Is<Guid[]>(deckIds =>
                deckIds.Length == 1 &&
                deckIds[0] == deletedDeckId),
            It.IsAny<CancellationToken>()),
            Times.Once);

        _deckCardRepository.Verify(x => x.AddDeckCardsAsync(
            It.Is<DeckCard[]>(deckCards =>
                deckCards.Length == 1 &&
                deckCards[0] == added),
            It.IsAny<CancellationToken>()),
            Times.Once);

        _deckCardRepository.Verify(x => x.EditDeckCardsByCardAsync(
            cardId,
            It.Is<DeckCard[]>(deckCards =>
                deckCards.Length == 1 &&
                deckCards[0] == editedRequested),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }
}