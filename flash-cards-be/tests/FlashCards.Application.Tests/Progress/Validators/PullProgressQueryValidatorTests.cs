
using FlashCards.Application.Progress.Queries.PullProgress;
using FlashCards.Application.Progress.Validators;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Progress.Validators;

public class PullProgressQueryValidatorTests
{
    private readonly PullProgressQueryValidator _validator;

    public PullProgressQueryValidatorTests()
    {
        _validator = new PullProgressQueryValidator();
    }

    private static PullProgressQuery ValidPullProgressQuery(IReadOnlyCollection<Guid>? ids = null)
    {
        ids ??= [Guid.NewGuid(), Guid.NewGuid()];

        return new PullProgressQuery(ids);
    }

    [Fact]
    public void Rejects_Invalid_Ids_In_Ids()
    {
        var model = ValidPullProgressQuery([Guid.Empty]);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor("Ids[0]");
    }

    [Fact]
    public void Reject_Empty_Ids()
    {
        var model = ValidPullProgressQuery([]);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Ids);
    }

    [Fact]
    public void Allows_Valid_Pull_Progress_Query()
    {
        var model = ValidPullProgressQuery();

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}