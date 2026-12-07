using FlashCards.Application.Progress.Queries.PullProgress;
using FluentValidation;

namespace FlashCards.Application.Progress.Validators;

public class PullProgressQueryValidator : AbstractValidator<PullProgressQuery>
{
    public PullProgressQueryValidator()
    {
        RuleFor(x => x.Ids)
            .NotEmpty().WithMessage("At least one card progress id is required.");

        RuleForEach(x => x.Ids)
            .NotEmpty();
    }
}