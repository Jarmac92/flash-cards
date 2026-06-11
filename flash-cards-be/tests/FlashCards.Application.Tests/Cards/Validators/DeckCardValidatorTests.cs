using FlashCards.Application.Cards.Validators;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Cards.Validators;

public class DeckCardValidatorTests
{
    private readonly DeckCardValidator _validator;

    public DeckCardValidatorTests()
    {
        _validator = new DeckCardValidator();
    }

    private static DeckCard ValidDeckCard() => new()
    {
        CardId = Guid.NewGuid(),
        DeckId = Guid.NewGuid(),
        Difficulty = CardDifficulty.Easy,
        Position = 1
    };

    [Fact]
    public void Rejects_Empty_CardId()
    {
        var model = ValidDeckCard();
        model.CardId = Guid.Empty;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.CardId);
    }

    [Fact]
    public void Rejects_Empty_DeckId()
    {
        var model = ValidDeckCard();
        model.DeckId = Guid.Empty;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.DeckId);
    }

    [Fact]
    public void Rejects_Invalid_Difficulty()
    {
        var model = ValidDeckCard();
        model.Difficulty = (CardDifficulty)(-5);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Difficulty);
    }

    [Fact]
    public void Rejects_Position_Less_Than_Minimum()
    {
        var model = ValidDeckCard();
        model.Position = -1;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Position);
    }

    [Fact]
    public void Allows_Position_At_Minimum()
    {
        var model = ValidDeckCard();
        model.Position = 0;

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveValidationErrorFor(x => x.Position);
    }

    [Fact]
    public void Allows_Valid_Deck_Card()
    {
        var model = ValidDeckCard();

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}