using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using FluentValidation;

namespace FlashCards.Application.Cards.Validators;

public class CardBlockValidator : AbstractValidator<CardBlock>
{
    public CardBlockValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
        RuleFor(x => x.CardId)
            .NotEmpty();
        RuleFor(x => x.Side)
            .IsInEnum();
        RuleFor(x => x.Type)
            .IsInEnum();

        When(x => x.Type == CardBlockType.Text, () =>
        {
            RuleFor(x => x.TextValue)
                .NotEmpty()
                .MaximumLength(CardBlockRules.TextValueMaxLength);

            RuleFor(x => x.ImageId)
                .Empty();
        });

        When(x => x.Type == CardBlockType.Markup, () =>
        {
            RuleFor(x => x.TextValue)
                .NotEmpty()
                .MaximumLength(CardBlockRules.MarkupValueMaxLength);

            RuleFor(x => x.ImageId)
                .Empty();
        });

        When(x => x.Type == CardBlockType.Image, () =>
        {
            RuleFor(x => x.ImageId)
                .NotNull()
                .NotEqual(Guid.Empty);

            RuleFor(x => x.TextValue)
                .Empty();
        });
    }
}