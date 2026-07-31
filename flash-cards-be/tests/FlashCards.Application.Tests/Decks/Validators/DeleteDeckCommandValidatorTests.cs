using FlashCards.Application.Decks.Commands.DeleteDeck;
using FlashCards.Application.Decks.Validators;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Decks.Validators;

public class DeleteDeckCommandValidatorTests
{
    private readonly DeleteDeckCommandValidator _validator;

    public DeleteDeckCommandValidatorTests()
    {
        _validator = new DeleteDeckCommandValidator();
    }

    [Fact]
    public void Rejects_Empty_Id()
    {
        var model = new DeleteDeckCommand([Guid.Empty]);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor("Ids[0]");
    }

    [Fact]
    public void Allows_Valid_Id()
    {
        var model = new DeleteDeckCommand([Guid.NewGuid()]);

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}