using FlashCards.Application.Common.Validators;
using FlashCards.Application.Decks.Commands.DeleteDeck;
using FluentValidation;

namespace FlashCards.Application.Decks.Validators;
public class DeleteDeckCommandValidator : AbstractValidator<DeleteDeckCommand>
{
    public DeleteDeckCommandValidator()
    {
        RuleForEach(x => x.Items)
            .SetValidator(new DeleteItemValidator());
    }
}