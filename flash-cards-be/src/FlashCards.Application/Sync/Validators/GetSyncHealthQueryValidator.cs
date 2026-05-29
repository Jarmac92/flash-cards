using FlashCards.Application.Sync.Queries.GetSyncHealth;
using FluentValidation;

public class GetSyncHealthQueryValidator
    : AbstractValidator<GetSyncHealthQuery>
{
    public GetSyncHealthQueryValidator()
    {
        RuleFor(x => x.CurrentSequence)
            .GreaterThanOrEqualTo(0);
    }
}