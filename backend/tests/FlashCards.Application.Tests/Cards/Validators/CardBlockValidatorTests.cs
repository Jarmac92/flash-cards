using FlashCards.Application.Cards.Validators;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using FlashCards.Testing.TestData;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Cards.Validators;

public class CardBlockValidatorTests
{
    private readonly CardBlockValidator _validator;

    public CardBlockValidatorTests()
    {
        _validator = new CardBlockValidator();
    }

    [Fact]
    public void Rejects_Empty_Id()
    {
        var model = BlockFactory.ValidBlock(id: Guid.Empty);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Id);
    }

    [Fact]
    public void Rejects_Empty_CardId()
    {
        var model = BlockFactory.ValidBlock(cardId: Guid.Empty);
        
        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.CardId);
    }

    [Fact]
    public void Rejects_Invalid_Side()
    {
        var model = BlockFactory.ValidBlock(side: (CardSide)3);
        
        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Side);
    }

    [Fact]
    public void Rejects_Invalid_Type()
    {
        var model = BlockFactory.ValidBlock(type: (CardBlockType)(-2));
        
        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Type);
    }

    [Fact]
    public void Rejects_Text_When_Text_Too_Long_And_Text_Type()
    {
        var model = BlockFactory.ValidBlock(textValue: new string('X', CardBlockRules.TextValueMaxLength + 1));
        
        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.TextValue);
    }

    [Fact]
    public void Allows_Text_When_Text_At_Maximum_Length_And_Text_Type()
    {
        var model = BlockFactory.ValidBlock(textValue: new string('X', CardBlockRules.TextValueMaxLength));

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveValidationErrorFor(x => x.TextValue);
    }

    [Fact]
    public void Rejects_Text_When_Null_And_Text_Type()
    {
        var model = BlockFactory.ValidBlock();
        model.TextValue = null;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.TextValue);
    }

    [Fact]
    public void Rejects_ImageId_Value_When_Text_Type()
    {
        var model = BlockFactory.ValidBlock(imageId: Guid.NewGuid());

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.ImageId);
    }

    [Fact]
    public void Rejects_Text_When_Text_Too_Long_And_Markup_Type()
    {
        var model = BlockFactory.ValidBlock(type: CardBlockType.Markup, textValue: new string('X', CardBlockRules.MarkupValueMaxLength + 1));

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.TextValue);
    }

    [Fact]
    public void Allows_Text_When_Text_At_Maximum_Length_And_Markup_Type()
    {
        var model = BlockFactory.ValidBlock(type: CardBlockType.Markup, textValue: new string('X', CardBlockRules.MarkupValueMaxLength));

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveValidationErrorFor(x => x.TextValue);
    }

    [Fact]
    public void Rejects_Text_When_Null_And_Markup_Type()
    {
        var model = BlockFactory.ValidBlock(type: CardBlockType.Markup);
        model.TextValue = null;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.TextValue);
    }

    [Fact]
    public void Rejects_ImageId_Value_When_Markup_Type()
    {
        var model = BlockFactory.ValidBlock(type: CardBlockType.Markup, imageId: Guid.NewGuid());

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.ImageId);
    }

    [Fact]
    public void Rejects_Text_Value_When_Image_Type()
    {
        var model = BlockFactory.ValidBlock(type: CardBlockType.Image, imageId: Guid.NewGuid(), textValue: "Example Question");

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.TextValue);
    }

    [Fact]
    public void Rejects_Null_ImageId_When_Image_Type()
    {
        var model = BlockFactory.ValidBlock(type: CardBlockType.Image, imageId: null);
        model.TextValue = null;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.ImageId);
    }

    [Fact]
    public void Rejects_Empty_ImageId_When_Image_Type()
    {
        var model = BlockFactory.ValidBlock(type: CardBlockType.Image, imageId: Guid.Empty);
        model.TextValue = null;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.ImageId);
    }

    [Fact]
    public void Allows_Proper_Values_When_Text_Type()
    {
        var model = BlockFactory.ValidBlock();
        
        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Allows_Proper_Values_When_Markup_Type()
    {
        var model = BlockFactory.ValidBlock(type: CardBlockType.Markup);

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Allows_Proper_Values_When_Image_Type()
    {
        var model = BlockFactory.ValidBlock(type: CardBlockType.Image, imageId: Guid.NewGuid());
        model.TextValue = null;

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}