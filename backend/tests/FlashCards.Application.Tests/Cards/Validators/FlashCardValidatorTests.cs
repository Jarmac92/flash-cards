using FlashCards.Application.Cards.Validators;
using FlashCards.Domain.Entities;
using FlashCards.Testing.TestData;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Cards.Validators;

public class FlashCardValidatorTests
{
    private readonly FlashCardValidator _validator;

    public FlashCardValidatorTests()
    {
        _validator = new FlashCardValidator();
    }

    [Fact]
    public void Rejects_Empty_Id()
    {
        var model = CardFactory.ValidCard(id: Guid.Empty);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Id);
    }

    [Fact]
    public void Rejects_Empty_Name()
    {
        var model = CardFactory.ValidCard(name: string.Empty);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Rejects_Name_Greater_Than_Maximum_Length()
    {
        var model = CardFactory.ValidCard(name: new string('X', FlashCardRules.NameMaximumLength + 1));

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Allows_Name_At_Maximum_Length()
    {
        var model = CardFactory.ValidCard(name: new string('X', FlashCardRules.NameMaximumLength));

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Rejects_Invalid_Version()
    {
        var model = CardFactory.ValidCard(version: -1);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Version);
    }

    [Fact]
    public void Rejects_Zero_Version()
    {
        var model = CardFactory.ValidCard(version: 0);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Version);
    }

    [Fact]
    public void Allows_Valid_Flash_Card()
    {
        var model = CardFactory.ValidCard();

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}