using FlashCards.Application.Sync.Queries.GetChanges;
using FlashCards.Application.Sync.Validators;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Sync.Validators;

public class GetChangesQueryValidatorTests
{
    private readonly SequenceQueryValidator<GetChangesQuery> _validator;

    public GetChangesQueryValidatorTests()
    {
        _validator = new SequenceQueryValidator<GetChangesQuery>();
    }

    [Fact]
    public void Allows_Zero_Sequence()
    {
        var model = new GetChangesQuery(0);
        var result = _validator.TestValidate(model);

        result.ShouldNotHaveValidationErrorFor(x => x.CurrentSequence);
    }

    [Fact]
    public void Allows_Positive_Sequence()
    {
        var model = new GetChangesQuery(5);
        var result = _validator.TestValidate(model);

        result.ShouldNotHaveValidationErrorFor(x => x.CurrentSequence);
    }

    [Fact]
    public void Rejects_Negative_Sequence()
    {
        var model = new GetChangesQuery(-9);
        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.CurrentSequence);
    }
}