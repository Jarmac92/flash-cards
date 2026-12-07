using FlashCards.Domain.Entities;
using FluentValidation;

namespace FlashCards.Application.Progress.Validators;
public class CardProgressValidator : AbstractValidator<CardProgress>
{
    public CardProgressValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
        RuleFor(x => x.CardId)
            .NotEmpty();
        RuleFor(x => x.DeckId)
            .NotEmpty();
        RuleFor(x => x.IntervalUnit)
            .IsInEnum();
        RuleFor(x => x.Version)
            .GreaterThan(0)
            .WithMessage("A valid version is required.");
    }
}