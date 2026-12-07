using FlashCards.Application.Decks.Validators;
using FlashCards.Domain.Entities;
using FlashCards.Testing.TestData;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Decks.Validators;

public class DeckValidatorTests
{
    private readonly DeckValidator _validator;

    public DeckValidatorTests()
    {
        _validator = new DeckValidator();
    }

    [Fact]
    public void Rejects_Empty_Id()
    {
        var model = DeckFactory.ValidDeck(id: Guid.Empty);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Id);
    }

    [Fact]
    public void Rejects_Empty_Name()
    {
        var model = DeckFactory.ValidDeck(name: string.Empty);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Rejects_Name_Greater_Than_Maximum_Length()
    {
        var model = DeckFactory.ValidDeck(name: new string('X', DeckRules.NameMaximumLength + 1));

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Allows_Name_At_Maximum_Length()
    {
        var model = DeckFactory.ValidDeck(name: new string('X', DeckRules.NameMaximumLength));

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Rejects_Invalid_Version()
    {
        var model = DeckFactory.ValidDeck(version: -1);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Version);
    }

    [Fact]
    public void Rejects_Zero_Version()
    {
        var model = DeckFactory.ValidDeck(version: 0);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Version);
    }

    [Fact]
    public void Allows_Valid_Deck()
    {
        var model = DeckFactory.ValidDeck();

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Allows_Valid_Deck_With_Description()
    {
        var model = DeckFactory.ValidDeck();
        model.Description = "Example Description";

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}