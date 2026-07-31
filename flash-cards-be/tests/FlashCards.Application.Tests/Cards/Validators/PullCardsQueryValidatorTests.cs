using FlashCards.Application.Cards.Queries.PullCards;
using FlashCards.Application.Cards.Validators;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Cards.Validators;

public class PullCardsQueryValidatorTests
{
    private readonly PullCardsQueryValidator _validator;

    public PullCardsQueryValidatorTests()
    {
        _validator = new PullCardsQueryValidator();
    }

    private static PullCardsQuery ValidPullCardsQuery(IReadOnlyCollection<Guid>? ids = null, IReadOnlyCollection<Guid>? deckIds = null)
    {
        ids ??= [Guid.NewGuid(), Guid.NewGuid()];
        deckIds ??= [Guid.NewGuid(), Guid.NewGuid()];

        return new PullCardsQuery(ids, deckIds);
    }

    [Fact]
    public void Rejects_Invalid_Ids_In_Ids()
    {
        var model = ValidPullCardsQuery([Guid.Empty]);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor("Ids[0]");
    }

    [Fact]
    public void Rejects_Invalid_Ids_In_DeckIds()
    {
        var model = ValidPullCardsQuery(null, [Guid.Empty]);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor("DeckIds[0]");
    }

    [Fact]
    public void Reject_Empty_Ids()
    {
        var model = ValidPullCardsQuery([]);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Ids);
    }

    [Fact]
    public void Allows_Valid_Pull_Cards_Query()
    {
        var model = ValidPullCardsQuery();

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}