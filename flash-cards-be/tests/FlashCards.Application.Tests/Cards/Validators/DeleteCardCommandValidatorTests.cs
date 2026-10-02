using FlashCards.Application.Cards.Commands.DeleteCard;
using FlashCards.Application.Cards.Validators;
using FlashCards.Application.Common.DTOs;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Sync.Validators;

public class DeleteCardCommandValidatorTests
{
    private readonly DeleteCardCommandValidator _validator;

    public DeleteCardCommandValidatorTests()
    {
        _validator = new DeleteCardCommandValidator();
    }

    [Fact]
    public void Rejects_Empty_Id()
    {
        var model = new DeleteCardCommand([new DeleteItem(Guid.Empty, 1), new DeleteItem(Guid.NewGuid(), 1)]);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor("Items[0].Id");
    }

    [Fact]
    public void Rejects_Invalid_Version()
    {
        var model = new DeleteCardCommand([new DeleteItem(Guid.NewGuid(), 1), new DeleteItem(Guid.NewGuid(), -2)]);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor("Items[1].Version");
    }

    [Fact]
    public void Allows_Valid_Items()
    {
        var model = new DeleteCardCommand([new DeleteItem(Guid.NewGuid(), 1), new DeleteItem(Guid.NewGuid(), 7)]);

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}
