using FlashCards.Application.Progress.Commands.ReviewProgress;
using FlashCards.Application.Progress.Validators;
using FlashCards.Application.Tests.TestData;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Progress.Validators;

public class ReviewProgressCommandValidatorTests
{
    private readonly ReviewProgressCommandValidator _validator;

    public ReviewProgressCommandValidatorTests()
    {
        _validator = new ReviewProgressCommandValidator();
    }
    private static ReviewProgressCommand ValidReviewProgressCommand(
        CardProgress? progress = null
    )
    {
        var Progress = progress ?? ProgressFactory.ValidProgress();

        return new ReviewProgressCommand(Progress);
    }

    [Fact]
    public void Rejects_Invalid_CardProgress()
    {
        var progress = ProgressFactory.ValidProgress(id: Guid.Empty);
        var model = ValidReviewProgressCommand(progress: progress);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Progress.Id);
    }

    [Fact]
    public void Allows_Valid_ReviewProgressCommand()
    {
        var model = ValidReviewProgressCommand();

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}