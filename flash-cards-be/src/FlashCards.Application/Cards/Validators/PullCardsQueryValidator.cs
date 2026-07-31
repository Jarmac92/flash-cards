using FlashCards.Application.Cards.Queries.PullCards;
using FluentValidation;

namespace FlashCards.Application.Cards.Validators;

public class PullCardsQueryValidator : AbstractValidator<PullCardsQuery>
{
    public PullCardsQueryValidator()
    {
        RuleFor(x => x.Ids)
            .NotEmpty().WithMessage("At least one card id is required.");

        RuleForEach(x => x.Ids)
            .NotEmpty();

        RuleForEach(x => x.DeckIds)
            .NotEmpty();
    }
}