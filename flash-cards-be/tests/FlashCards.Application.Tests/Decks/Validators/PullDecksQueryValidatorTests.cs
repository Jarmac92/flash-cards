using FlashCards.Application.Decks.Queries.PullDecks;
using FlashCards.Application.Decks.Validators;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Decks.Validators;

public class PullDecksQueryValidatorTests
{
    private readonly PullDecksQueryValidator _validator;

    public PullDecksQueryValidatorTests()
    {
        _validator = new PullDecksQueryValidator();
    }

    private static PullDecksQuery ValidPullDecksQuery(IReadOnlyCollection<Guid>? ids = null)
    {
        ids ??= [Guid.NewGuid(), Guid.NewGuid()];

        return new PullDecksQuery(ids);
    }

    [Fact]
    public void Rejects_Invalid_Ids_In_Ids()
    {
        var model = ValidPullDecksQuery([Guid.Empty]);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor("Ids[0]");
    }

    [Fact]
    public void Reject_Empty_Ids()
    {
        var model = ValidPullDecksQuery([]);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Ids);
    }

    [Fact]
    public void Allows_Valid_Pull_Cards_Query()
    {
        var model = ValidPullDecksQuery();

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}