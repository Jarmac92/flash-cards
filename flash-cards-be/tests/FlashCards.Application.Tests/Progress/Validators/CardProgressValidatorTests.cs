using FlashCards.Application.Progress.Validators;
using FlashCards.Application.Tests.TestData;
using FlashCards.Domain.Enums;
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
        var model = ProgressFactory.ValidProgress();
        model.Id = Guid.Empty;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Id);
    }

    [Fact]
    public void Rejects_Empty_CardId()
    {
        var model = ProgressFactory.ValidProgress();
        model.CardId = Guid.Empty;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.CardId);
    }

    [Fact]
    public void Rejects_Empty_DeckId()
    {
        var model = ProgressFactory.ValidProgress();
        model.DeckId = Guid.Empty;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.DeckId);
    }

    [Fact]
    public void Rejects_Invalid_Interval_Unit()
    {
        var model = ProgressFactory.ValidProgress();
        model.IntervalUnit = (IntervalUnit)4;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.IntervalUnit);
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
        var model = ProgressFactory.ValidProgress();
        model.DeckListId = Guid.NewGuid();

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}