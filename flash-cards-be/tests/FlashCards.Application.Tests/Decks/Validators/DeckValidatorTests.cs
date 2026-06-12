using FlashCards.Application.Decks.Validators;
using FlashCards.Domain.Entities;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Decks.Validators;

public class DeckValidatorTests
{
    private readonly DeckValidator _validator;

    public DeckValidatorTests()
    {
        _validator = new DeckValidator();
    }

    private static Deck ValidDeck() => new()
    {
        Id = Guid.NewGuid(),
        Name = "Example Deck",
        CreatedAt = DateTimeOffset.UtcNow,
        UpdatedAt = DateTimeOffset.UtcNow
    };

    [Fact]
    public void Rejects_Empty_Id()
    {
        var model = ValidDeck();
        model.Id = Guid.Empty;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Id);
    }

    [Fact]
    public void Rejects_Empty_Name()
    {
        var model = ValidDeck();
        model.Name = string.Empty;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Rejects_Name_Greater_Than_Maximum_Length()
    {
        var model = ValidDeck();
        model.Name = new string('X', DeckRules.NameMaximumLength + 1);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Allows_Name_At_Maximum_Length()
    {
        var model = ValidDeck();
        model.Name = new string('X', DeckRules.NameMaximumLength);

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Allows_Valid_Deck()
    {
        var model = ValidDeck();

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Allows_Valid_Deck_With_Description()
    {
        var model = ValidDeck();
        model.Description = "Example Description";

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}