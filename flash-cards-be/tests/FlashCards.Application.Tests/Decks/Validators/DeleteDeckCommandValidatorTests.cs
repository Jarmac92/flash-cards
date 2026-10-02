using FlashCards.Application.Common.DTOs;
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
        var model = new DeleteDeckCommand([new DeleteItem(Guid.Empty, 1), new DeleteItem(Guid.NewGuid(), 1)]);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor("Items[0].Id");
    }

    [Fact]
    public void Rejects_Invalid_Version()
    {
        var model = new DeleteDeckCommand([new DeleteItem(Guid.NewGuid(), 1), new DeleteItem(Guid.NewGuid(), -2)]);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor("Items[1].Version");
    }

    [Fact]
    public void Allows_Valid_Items()
    {
        var model = new DeleteDeckCommand([new DeleteItem(Guid.NewGuid(), 1), new DeleteItem(Guid.NewGuid(), 7)]);

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}