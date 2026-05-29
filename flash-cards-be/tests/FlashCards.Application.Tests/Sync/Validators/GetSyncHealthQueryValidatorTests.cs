using FlashCards.Application.Sync.Queries.GetSyncHealth;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Sync.Validators;

public class GetSyncHealthQueryValidatorTests
{
    private readonly GetSyncHealthQueryValidator _validator;

    public GetSyncHealthQueryValidatorTests()
    {
        _validator = new GetSyncHealthQueryValidator();
    }

    [Fact]
    public void Allows_Zero_Sequence()
    {
        var model = new GetSyncHealthQuery(0);
        var result = _validator.TestValidate(model);

        result.ShouldNotHaveValidationErrorFor(x => x.CurrentSequence);
    }

    [Fact]
    public void Allows_Positive_Sequence()
    {
        var model = new GetSyncHealthQuery(5);
        var result = _validator.TestValidate(model);

        result.ShouldNotHaveValidationErrorFor(x => x.CurrentSequence);
    }

    [Fact]
    public void Rejects_Negative_Sequence()
    {
        var model = new GetSyncHealthQuery(-9);
        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.CurrentSequence);
    }
}