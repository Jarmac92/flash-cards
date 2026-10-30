using FlashCards.Application.Decks.Queries.PullDecks;
using FluentValidation;

namespace FlashCards.Application.Decks.Validators;

public class PullDecksQueryValidator : AbstractValidator<PullDecksQuery>
{
    public PullDecksQueryValidator()
    {
        RuleFor(x => x.Ids)
            .NotEmpty().WithMessage("At least one deck id is required.");

        RuleForEach(x => x.Ids)
            .NotEmpty();
    }
}