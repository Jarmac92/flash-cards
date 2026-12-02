using FlashCards.Application.Progress.Validators;
using FlashCards.Domain.Enums;
using FlashCards.Testing.TestData;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Progress.Validators;

public class CardProgressValidatorTests
{
    private readonly CardProgressValidator _validator;

    public CardProgressValidatorTests()
    {
        _validator = new CardProgressValidator();
    }

    [Fact]
    public void Rejects_Empty_Id()
    {
        var model = ProgressFactory.ValidProgress(id: Guid.Empty);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Id);
    }

    [Fact]
    public void Rejects_Empty_CardId()
    {
        var model = ProgressFactory.ValidProgress(cardId: Guid.Empty);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.CardId);
    }

    [Fact]
    public void Rejects_Empty_DeckId()
    {
        var model = ProgressFactory.ValidProgress(deckId: Guid.Empty);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.DeckId);
    }

    [Fact]
    public void Rejects_Invalid_Interval_Unit()
    {
        var model = ProgressFactory.ValidProgress(intervalUnit: (IntervalUnit)4);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.IntervalUnit);
    }

    [Fact]
    public void Rejects_Invalid_Version()
    {
        var model = ProgressFactory.ValidProgress(version: -1);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Version);
    }

    [Fact]
    public void Rejects_Zero_Version()
    {
        var model = ProgressFactory.ValidProgress(version: 0);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Version);
    }

    [Fact]
    public void Allows_Valid_Progress()
    {
        var model = ProgressFactory.ValidProgress();

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Allows_Valid_Progress_With_DeckListId()
    {
        var model = ProgressFactory.ValidProgress(deckListId: Guid.NewGuid());

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}