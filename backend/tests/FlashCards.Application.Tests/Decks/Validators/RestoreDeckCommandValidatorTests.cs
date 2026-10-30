using FlashCards.Application.Decks.Commands.RestoreDeck;
using FlashCards.Application.Decks.Validators;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using FlashCards.Testing.TestData;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Decks.Validators;

public class RestoreDeckCommandValidatorTests
{
    private readonly DeckCommandValidator<RestoreDeckCommand> _validator;

    public RestoreDeckCommandValidatorTests()
    {
        _validator = new DeckCommandValidator<RestoreDeckCommand>();
    }

    private static RestoreDeckCommand ValidRestoreDeckCommand(Deck? deck = null, DeckCard[]? deckCards = null, DeckChild[]? deckChildren = null)
    {
        var deckId = Guid.NewGuid();

        deck ??= DeckFactory.ValidDeck(id: deckId);
        deckCards ??=
        [
            DeckCardFactory.ValidDeckCard(deckId: deckId)
        ];
        deckChildren ??= [];

        return new RestoreDeckCommand(deck, deckCards, deckChildren);
    }

    [Fact]
    public void Rejects_Invalid_Deck_Id()
    {
        var model = ValidRestoreDeckCommand();
        model.Deck.Id = Guid.Empty;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Deck.Id);
    }

    [Fact]
    public void Rejects_Invalid_DeckCard()
    {
        var model = ValidRestoreDeckCommand();

        model.DeckCards[0].DeckId = Guid.Empty;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor("DeckCards[0].DeckId");
    }

    [Fact]
    public void Rejects_DeckCard_With_Different_DeckId()
    {
        var model = ValidRestoreDeckCommand();

        model.DeckCards[0].DeckId = Guid.NewGuid();

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.DeckCards);
    }

    [Fact]
    public void Rejects_Duplicate_DeckCards()
    {
        var cardId = Guid.NewGuid();
        var deckId = Guid.NewGuid();

        DeckCard[] deckCards =
        [
            DeckCardFactory.ValidDeckCard(cardId: cardId, deckId: deckId),
            DeckCardFactory.ValidDeckCard(cardId: cardId, deckId: deckId)
        ];

        var model = ValidRestoreDeckCommand(null, deckCards);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.DeckCards);
    }

    [Fact]
    public void Rejects_Invalid_DeckChild()
    {
        var deckId = Guid.NewGuid();

        DeckChild[] deckChildren =
        [
          DeckChildFactory.ValidDeckChild(childDeckId: Guid.Empty)
        ];

        var model = ValidRestoreDeckCommand(null, [], deckChildren);

        model.Deck.Id = deckId;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor("DeckChildren[0].ChildDeckId");
    }

    [Fact]
    public void Rejects_DeckChild_With_Different_DeckId()
    {
        DeckChild[] deckChildren =
        [
          DeckChildFactory.ValidDeckChild()
        ];

        var model = ValidRestoreDeckCommand(null, [], deckChildren);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.DeckChildren);
    }

    [Fact]
    public void Rejects_Duplicate_DeckChildren()
    {
        var deckId = Guid.NewGuid();
        var childId = Guid.NewGuid();

        DeckChild[] deckChildren =
        [
          DeckChildFactory.ValidDeckChild(parentDeckId: deckId, childDeckId: childId),
          DeckChildFactory.ValidDeckChild(parentDeckId: deckId, childDeckId: childId)
        ];

        var model = ValidRestoreDeckCommand(null, [], deckChildren);

        model.Deck.Id = deckId;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.DeckChildren);
    }

    [Fact]
    public void Rejects_DeckChildren_When_Deck_Type()
    {
        var deckId = Guid.NewGuid();

        DeckChild[] deckChildren =
        [
          DeckChildFactory.ValidDeckChild(parentDeckId: deckId)
        ];

        var model = ValidRestoreDeckCommand(null, [], deckChildren);

        model.Deck.Id = deckId;
        model.Deck.Type = DeckType.Deck;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.DeckChildren);
    }

    [Fact]
    public void Rejects_DeckCards_When_DeckList_Type()
    {
        var model = ValidRestoreDeckCommand();

        model.Deck.Type = DeckType.DeckList;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.DeckCards);
    }

    [Fact]
    public void Allows_Valid_Restore_Deck_Command()
    {
        var model = ValidRestoreDeckCommand();

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Allows_Valid_Restore_Deck_Command_With_No_Deck_Cards_Or_Deck_Children()
    {
        var model = ValidRestoreDeckCommand(null, [], []);

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}