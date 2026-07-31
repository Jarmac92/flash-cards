using FlashCards.Application.Decks.Commands.DeleteDeckCards;
using FlashCards.Application.Decks.Validators;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Decks.Validators;

public class DeleteDeckCardsCommandValidatorTests
{
    private readonly DeleteDeckCardsCommandValidator _validator;

    public DeleteDeckCardsCommandValidatorTests()
    {
        _validator = new DeleteDeckCardsCommandValidator();
    }

    private static DeleteDeckCardsCommand ValidCommand(Guid? passDeckId = null, Guid[]? passDeckCardIds = null)
    {
        var deckId = passDeckId ?? Guid.NewGuid();

        var deckCardId1 = Guid.NewGuid();

        var deckCardIds = passDeckCardIds ?? [deckCardId1];

        return new DeleteDeckCardsCommand(deckCardIds, deckId);
    }

    [Fact]
    public void Rejects_Empty_Deck_Card_Ids()
    {
        var model = ValidCommand(passDeckCardIds: []);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.DeckCardIds);
    }

    [Fact]
    public void Rejects_Invalid_Deck_Card_Id()
    {
        var deckCardId1 = Guid.Empty;

        var model = ValidCommand(passDeckCardIds: [deckCardId1]);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor("DeckCardIds[0]");
    }

    [Fact]
    public void Rejects_Invalid_Deck_Id()
    {
        var model = ValidCommand(passDeckId: Guid.Empty);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.DeckId);
    }

    [Fact]
    public void Allows_Valid_Add_Deck_Cards_Command()
    {
        var model = ValidCommand();

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}