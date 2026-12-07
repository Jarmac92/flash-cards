using FlashCards.Application.Decks.Validators;
using FlashCards.Testing.TestData;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Decks.Validators;

public class DeckChildValidatorTests
{
    private readonly DeckChildValidator _validator;

    public DeckChildValidatorTests()
    {
        _validator = new DeckChildValidator();
    }

    [Fact]
    public void Rejects_Empty_Id()
    {
        var model = DeckChildFactory.ValidDeckChild(parentDeckId: Guid.Empty);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.ParentDeckId);
    }

    [Fact]
    public void Rejects_Empty_Child_Id()
    {
        var model = DeckChildFactory.ValidDeckChild(childDeckId: Guid.Empty);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.ChildDeckId);
    }

    [Fact]
    public void Allows_Valid_DeckChild()
    {
        var model = DeckChildFactory.ValidDeckChild();

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}