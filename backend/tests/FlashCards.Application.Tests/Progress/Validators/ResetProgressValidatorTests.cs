using FlashCards.Application.Progress.Commands.ResetProgress;
using FlashCards.Application.Progress.Validators;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Progress.Validators;

public class ResetProgressCommandValidatorTests
{
    private readonly ResetProgressCommandValidator _validator;

    public ResetProgressCommandValidatorTests()
    {
        _validator = new ResetProgressCommandValidator();
    }

    private static ResetProgressCommand ValidResetProgressCommand(
        Guid? deckId = null,
        Guid? deckListId = null,
        DateTimeOffset? nextReview = null
    )
    {
        var DeckId = deckId ?? Guid.NewGuid();
        var DeckListId = deckListId ?? Guid.Empty;
        var NextReview = nextReview ?? DateTimeOffset.UtcNow;

        return new ResetProgressCommand(DeckId, DeckListId, NextReview);
    }

    [Fact]
    public void Rejects_Empty_Id()
    {
        var model = ValidResetProgressCommand(deckId: Guid.Empty);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.DeckId);
    }

    [Fact]
    public void Rejects_Not_UTC_Time()
    {
        var model = ValidResetProgressCommand(nextReview: DateTimeOffset.Now.ToOffset(TimeSpan.FromHours(-6)));

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.NextReview);
    }

    [Fact]
    public void Allows_Valid_ResetProgressCommand()
    {
        var model = ValidResetProgressCommand();

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}