using FlashCards.Application.Cards.Commands.DeleteCard;
using FlashCards.Application.Common.Validators;
using FluentValidation;

namespace FlashCards.Application.Cards.Validators;

public class DeleteCardCommandValidator : AbstractValidator<DeleteCardCommand>
{
    public DeleteCardCommandValidator()
    {
        RuleForEach(x => x.Items)
            .SetValidator(new DeleteItemValidator());
    }
}