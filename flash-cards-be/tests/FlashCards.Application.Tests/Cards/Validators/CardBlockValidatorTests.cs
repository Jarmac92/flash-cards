using FlashCards.Application.Cards.Validators;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Cards.Validators;

public class CardBlockValidatorTests
{
    private readonly CardBlockValidator _validator;

    public CardBlockValidatorTests()
    {
        _validator = new CardBlockValidator();
    }

    private static CardBlock ValidTextBlock() => new()
    {
        Id = Guid.NewGuid(),
        CardId = Guid.NewGuid(),
        Side = CardSide.Front,
        Type = CardBlockType.Text,
        TextValue = "Example Question"
    };

    private static CardBlock ValidMarkupBlock() => new()
    {
        Id = Guid.NewGuid(),
        CardId = Guid.NewGuid(),
        Side = CardSide.Front,
        Type = CardBlockType.Markup,
        TextValue = "let solution = example"
    };

    private static CardBlock ValidImageBlock() => new()
    {
        Id = Guid.NewGuid(),
        CardId = Guid.NewGuid(),
        Side = CardSide.Front,
        Type = CardBlockType.Image,
        ImageId = Guid.NewGuid()
    };

    [Fact]
    public void Rejects_Empty_Id()
    {
        var model = ValidTextBlock();
        model.Id = Guid.Empty;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Id);
    }

    [Fact]
    public void Rejects_Empty_CardId()
    {
        var model = ValidTextBlock();
        model.CardId = Guid.Empty;
        
        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.CardId);
    }

    [Fact]
    public void Rejects_Invalid_Side()
    {
        var model = ValidTextBlock();
        model.Side = (CardSide)3;
        
        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Side);
    }

    [Fact]
    public void Rejects_Invalid_Type()
    {
        var model = ValidTextBlock();
        model.Type = (CardBlockType)(-2);
        
        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Type);
    }

    [Fact]
    public void Rejects_Text_When_Text_Too_Long_And_Text_Type()
    {
        var model = ValidTextBlock();
        model.TextValue = new string('X', CardBlockRules.TextValueMaxLength + 1);
        
        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.TextValue);
    }

    [Fact]
    public void Allows_Text_When_Text_At_Maximum_Length_And_Text_Type()
    {
        var model = ValidTextBlock();
        model.TextValue = new string('X', CardBlockRules.TextValueMaxLength);

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveValidationErrorFor(x => x.TextValue);
    }

    [Fact]
    public void Rejects_Text_When_Null_And_Text_Type()
    {
        var model = ValidTextBlock();
        model.TextValue = null;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.TextValue);
    }

    [Fact]
    public void Rejects_ImageId_Value_When_Text_Type()
    {
        var model = ValidTextBlock();
        model.ImageId = Guid.NewGuid();

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.ImageId);
    }

    [Fact]
    public void Rejects_Text_When_Text_Too_Long_And_Markup_Type()
    {
        var model = ValidMarkupBlock();
        model.TextValue = new string('X', CardBlockRules.MarkupValueMaxLength + 1);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.TextValue);
    }

    [Fact]
    public void Allows_Text_When_Text_At_Maximum_Length_And_Markup_Type()
    {
        var model = ValidMarkupBlock();
        model.TextValue = new string('X', CardBlockRules.MarkupValueMaxLength);

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveValidationErrorFor(x => x.TextValue);
    }

    [Fact]
    public void Rejects_Text_When_Null_And_Markup_Type()
    {
        var model = ValidMarkupBlock();
        model.TextValue = null;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.TextValue);
    }

    [Fact]
    public void Rejects_ImageId_Value_When_Markup_Type()
    {
        var model = ValidMarkupBlock();
        model.ImageId = Guid.NewGuid();

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.ImageId);
    }

    [Fact]
    public void Rejects_Text_Value_When_Image_Type()
    {
        var model = ValidImageBlock();
        model.TextValue = "Example Question";

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.TextValue);
    }

    [Fact]
    public void Rejects_Null_ImageId_When_Image_Type()
    {
        var model = ValidImageBlock();
        model.ImageId = null;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.ImageId);
    }

    [Fact]
    public void Rejects_Empty_ImageId_When_Image_Type()
    {
        var model = ValidImageBlock();
        model.ImageId = Guid.Empty;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.ImageId);
    }

    [Fact]
    public void Allows_Proper_Values_When_Text_Type()
    {
        var model = ValidTextBlock();
        
        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Allows_Proper_Values_When_Markup_Type()
    {
        var model = ValidMarkupBlock();

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Allows_Proper_Values_When_Image_Type()
    {
        var model = ValidImageBlock();

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}