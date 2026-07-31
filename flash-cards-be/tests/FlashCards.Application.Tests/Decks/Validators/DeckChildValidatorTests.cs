using FlashCards.Application.Decks.Validators;
using FlashCards.Domain.Entities;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Decks.Validators;

public class DeckChildValidatorTests
{
    private readonly DeckChildValidator _validator;

    public DeckChildValidatorTests()
    {
        _validator = new DeckChildValidator();
    }

    private static DeckChild ValidDeckChild() => new()
    {
        ParentDeckId = Guid.NewGuid(),
        ChildDeckId = Guid.NewGuid(),
    };

    [Fact]
    public void Rejects_Empty_Id()
    {
        var model = ValidDeckChild();
        model.ParentDeckId = Guid.Empty;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.ParentDeckId);
    }

    [Fact]
    public void Rejects_Empty_Child_Id()
    {
        var model = ValidDeckChild();
        model.ChildDeckId = Guid.Empty;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.ChildDeckId);
    }

    [Fact]
    public void Allows_Valid_DeckChild()
    {
        var model = ValidDeckChild();

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}