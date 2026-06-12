using FlashCards.Application.Decks.Commands.DeleteDeck;
using FluentValidation;

namespace FlashCards.Application.Decks.Validators;
public class DeleteDeckCommandValidator : AbstractValidator<DeleteDeckCommand>
{
    public DeleteDeckCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}