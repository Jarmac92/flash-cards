using FlashCards.Application.Decks.Commands.CreateDeck;
using FlashCards.Application.Decks.Validators;
using FlashCards.Domain.Entities;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Decks.Validators;

public class CreateDeckCommandValidatorTests
{
    private readonly DeckCommandValidator<CreateDeckCommand> _validator;

    public CreateDeckCommandValidatorTests()
    {
        _validator = new DeckCommandValidator<CreateDeckCommand>();
    }

    private static CreateDeckCommand ValidCommand()
    {
        var deck = new Deck
        {
            Id = Guid.NewGuid(),
            Name = "Example Deck"
        };

        return new CreateDeckCommand(deck);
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