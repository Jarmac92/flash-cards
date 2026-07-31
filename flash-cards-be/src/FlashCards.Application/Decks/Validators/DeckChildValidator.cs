using FlashCards.Domain.Entities;
using FluentValidation;

namespace FlashCards.Application.Decks.Validators;
public class DeckChildValidator : AbstractValidator<DeckChild>
{
    public DeckChildValidator()
    {
        RuleFor(x => x.ParentDeckId)
            .NotEmpty();
        RuleFor(x => x.ChildDeckId)
            .NotEmpty();
    }
}