using FlashCards.Application.Cards.Validators;
using FlashCards.Domain.Entities;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Cards.Validators;

public class FlashCardValidatorTests
{
    private readonly FlashCardValidator _validator;

    public FlashCardValidatorTests()
    {
        _validator = new FlashCardValidator();
    }

    private static FlashCard ValidFlashCard() => new()
    {
        Id = Guid.NewGuid(),
        Name = "Card 1",
        CreatedAt = DateTimeOffset.UtcNow,
        UpdatedAt = DateTimeOffset.UtcNow
    };

    [Fact]
    public void Rejects_Empty_Id()
    {
        var model = ValidFlashCard();
        model.Id = Guid.Empty;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Id);
    }

    [Fact]
    public void Rejects_Empty_Name()
    {
        var model = ValidFlashCard();
        model.Name = string.Empty;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Rejects_Name_Greater_Than_Maximum_Length()
    {
        var model = ValidFlashCard();
        model.Name = new string('X', FlashCardRules.NameMaximumLength + 1);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Allows_Name_At_Maximum_Length()
    {
        var model = ValidFlashCard();
        model.Name = new string('X', FlashCardRules.NameMaximumLength);

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Allows_Valid_Flash_Card()
    {
        var model = ValidFlashCard();

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}