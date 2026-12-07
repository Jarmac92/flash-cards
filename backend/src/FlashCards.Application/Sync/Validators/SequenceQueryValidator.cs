using FlashCards.Application.Interfaces;
using FluentValidation;

namespace FlashCards.Application.Sync.Validators;
public class SequenceQueryValidator<T> : AbstractValidator<T> where T: ISequenceQuery
{
    public SequenceQueryValidator()
    {
        RuleFor(x => x.CurrentSequence)
            .GreaterThanOrEqualTo(0);
    }
}