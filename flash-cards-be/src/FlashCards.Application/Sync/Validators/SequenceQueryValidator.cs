using FlashCards.Application.Interfaces;
using FluentValidation;

namespace FlashCards.Application.Validators;
public class SequenceQueryValidator<T> : AbstractValidator<T> where T: ISequenceQuery
{
    public SequenceQueryValidator()
    {
        RuleFor(x => x.CurrentSequence)
            .GreaterThanOrEqualTo(0);
    }
}