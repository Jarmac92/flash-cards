using FlashCards.Application.Cards.Commands.DeleteCard;
using FlashCards.Application.Cards.Validators;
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
        var model = new DeleteCardCommand([Guid.Empty]);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor("Ids[0]");
    }

    [Fact]
    public void Allows_Valid_Id()
    {
        var model = new DeleteCardCommand([Guid.NewGuid()]);

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}
