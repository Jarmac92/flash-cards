using FlashCards.Application.Cards.Commands.RestoreCard;
using FlashCards.Application.Cards.Validators;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Sync.Validators;

public class RestoreCardCommandValidatorTests
{
    private readonly CardCommandValidator<RestoreCardCommand> _validator;

    public RestoreCardCommandValidatorTests()
    {
        _validator = new CardCommandValidator<RestoreCardCommand>();
    }

    private static RestoreCardCommand ValidRestoreCardCommand(FlashCard? card = null, CardBlock[]? blocks = null, DeckCard[]? deckCards = null)
    {
        card ??= new FlashCard
        {
            Id = Guid.NewGuid(),
            Name = "Card 1",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        blocks ??=
        [
            new CardBlock
            {
                Id = Guid.NewGuid(),
                CardId = card.Id,
                Side = CardSide.Front,
                Type = CardBlockType.Text,
                TextValue = "Example Question"
            },
            new CardBlock
            {
                Id = Guid.NewGuid(),
                CardId = card.Id,
                Side = CardSide.Back,
                Type = CardBlockType.Text,
                TextValue = "Example Answer"
            }
        ];
        deckCards ??=
        [
            new DeckCard
            {
                CardId = card.Id,
                DeckId = Guid.NewGuid(),
                Difficulty = CardDifficulty.Easy,
                Position = 0
            }
        ];

        return new RestoreCardCommand(card, blocks, deckCards);
    }

    [Fact]
    public void Rejects_With_Less_Than_2_Blocks()
    {
        CardBlock[] blocks =
        [
            new CardBlock
            {
                Id = Guid.NewGuid(),
                CardId = Guid.NewGuid(),
                Side = CardSide.Front,
                Type = CardBlockType.Text,
                TextValue = "Example Question"
            }
        ];

        var model = ValidRestoreCardCommand(null, blocks);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Blocks);
    }

    [Fact]
    public void Rejects_Without_Both_Front_And_Back_Blocks()
    {
        CardBlock[] blocks =
        [
            new CardBlock
            {
                Id = Guid.NewGuid(),
                CardId = Guid.NewGuid(),
                Side = CardSide.Front,
                Type = CardBlockType.Text,
                TextValue = "Example Question"
            },
            new CardBlock
            {
                Id = Guid.NewGuid(),
                CardId = Guid.NewGuid(),
                Side = CardSide.Front,
                Type = CardBlockType.Text,
                TextValue = "Example Question"
            }
        ];

        var model = ValidRestoreCardCommand(null, blocks);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Blocks);
    }

    [Fact]
    public void Rejects_Invalid_Card()
    {
        var card = new FlashCard
        {
            Id = Guid.Empty,
            Name = "Card 1",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        var model = ValidRestoreCardCommand(card);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Card.Id);
    }

    [Fact]
    public void Rejects_Invalid_Block()
    {
        var model = ValidRestoreCardCommand();

        model.Blocks[0].Id = Guid.Empty;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor("Blocks[0].Id");
    }

    [Fact]
    public void Rejects_Invalid_DeckCard()
    {
        var model = ValidRestoreCardCommand();

        model.DeckCards[0].DeckId = Guid.Empty;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor("DeckCards[0].DeckId");
    }

    [Fact]
    public void Rejects_Block_With_Different_CardId()
    {
        var model = ValidRestoreCardCommand();

        model.Blocks[0].CardId = Guid.NewGuid();

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Blocks);
    }

    [Fact]
    public void Rejects_DeckCard_With_Different_CardId()
    {
        var model = ValidRestoreCardCommand();

        model.DeckCards[0].CardId = Guid.NewGuid();

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.DeckCards);
    }

    [Fact]
    public void Rejects_Duplicate_DeckCards()
    {
        var cardId = Guid.NewGuid();
        var deckId = Guid.NewGuid();

        DeckCard[] deckCards =
        [
            new DeckCard
            {
                CardId = cardId,
                DeckId = deckId,
                Difficulty = CardDifficulty.Easy,
                Position = 0
            },
            new DeckCard
            {
                CardId = cardId,
                DeckId = deckId,
                Difficulty = CardDifficulty.Easy,
                Position = 0
            },
        ];

        var model = ValidRestoreCardCommand(null, null, deckCards);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.DeckCards);
    }

    [Fact]
    public void Allows_Valid_Restore_Card_Command()
    {
        var model = ValidRestoreCardCommand();

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Allows_Valid_Restore_Card_Command_With_No_Deck_Cards()
    {
        var model = ValidRestoreCardCommand(null, null, []);

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}