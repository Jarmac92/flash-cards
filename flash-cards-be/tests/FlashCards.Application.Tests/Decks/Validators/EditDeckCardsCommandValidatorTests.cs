using FlashCards.Application.Decks.Commands.EditDeckCards;
using FlashCards.Application.Decks.Validators;
using FlashCards.Domain.Entities;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Decks.Validators;

public class EditDeckCardsCommandValidatorTests
{
    private readonly DeckCardCommandValidator<EditDeckCardsCommand> _validator;

    public EditDeckCardsCommandValidatorTests()
    {
        _validator = new DeckCardCommandValidator<EditDeckCardsCommand>();
    }

    private static EditDeckCardsCommand ValidCommand(Guid? passDeckId = null, DeckCard[]? passDeckCards = null)
    {
        var deckId = passDeckId ?? Guid.NewGuid();

        var deckCard = new DeckCard
        {
            DeckId = deckId,
            CardId = Guid.NewGuid()
        };

        DeckCard[] dcs = passDeckCards ?? [deckCard];

        return new EditDeckCardsCommand(dcs, deckId);
    }

    [Fact]
    public void Rejects_Empty_Deck_Cards()
    {
        var model = ValidCommand(passDeckCards: []);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.DeckCards);
    }

    [Fact]
    public void Rejects_Invalid_Deck_Card()
    {
        var deckCard = new DeckCard
        {
            DeckId = Guid.Empty,
            CardId = Guid.NewGuid()    
        };

        var model = ValidCommand(passDeckCards: [deckCard]);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor("DeckCards[0].DeckId");
    }

    [Fact]
    public void Rejects_Invalid_Deck_Id()
    {
        var model = ValidCommand(passDeckId: Guid.Empty);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.DeckId);
    }

    [Fact]
    public void Rejects_Deck_Cards_Not_In_Deck()
    {
        var deckCard = new DeckCard
        {
            DeckId = Guid.NewGuid(),
            CardId = Guid.NewGuid()    
        };

        var model = ValidCommand(passDeckCards: [deckCard]);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.DeckCards);
    }

    [Fact]
    public void Allows_Valid_Add_Deck_Cards_Command()
    {
        var model = ValidCommand();

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}