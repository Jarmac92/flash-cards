using FlashCards.Application.Decks.Commands.EditDeck;
using FlashCards.Application.Decks.Validators;
using FlashCards.Domain.Entities;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Decks.Validators;

public class EditDeckCommandValidatorTests
{
    private readonly DeckCommandValidator<EditDeckCommand> _validator;

    public EditDeckCommandValidatorTests()
    {
        _validator = new DeckCommandValidator<EditDeckCommand>();
    }

    private static EditDeckCommand ValidCommand()
    {
        var deck = new Deck
        {
            Id = Guid.NewGuid(),
            Name = "Example Deck"
        };

        return new EditDeckCommand(deck);
    }

    [Fact]
    public void Rejects_Invalid_Deck()
    {
        var model = ValidCommand();
        model.Deck.Id = Guid.Empty;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Deck.Id);
    }

    [Fact]
    public void Allows_Valid_Create_Deck_Command()
    {
        var model = ValidCommand();

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}