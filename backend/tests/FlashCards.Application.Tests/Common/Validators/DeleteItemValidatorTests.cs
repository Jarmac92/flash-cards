using FlashCards.Application.Common.DTOs;
using FlashCards.Application.Common.Validators;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Decks.Validators;

public class DeleteItemValidatorTests
{
    private readonly DeleteItemValidator _validator;

    public DeleteItemValidatorTests()
    {
        _validator = new DeleteItemValidator();
    }

    [Fact]
    public void Rejects_Empty_Id()
    {
        var model = new DeleteItem(Guid.Empty, 2);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Id);
    }

    [Fact]
    public void Rejects_Invalid_Version()
    {
        var model = new DeleteItem(Guid.NewGuid(), 0);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Version);
    }

    [Fact]
    public void Allows_Valid_Delete_Item()
    {
        var model = new DeleteItem(Guid.NewGuid(), 1);

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}