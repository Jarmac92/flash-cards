using FlashCards.Application.Cards.Commands.DeleteCard;
using FluentValidation;

namespace FlashCards.Application.Cards.Validators;

public class DeleteCardCommandValidator : AbstractValidator<DeleteCardCommand>
{
    public DeleteCardCommandValidator()
    {
        RuleForEach(x => x.Ids)
            .NotEmpty();
    }
}