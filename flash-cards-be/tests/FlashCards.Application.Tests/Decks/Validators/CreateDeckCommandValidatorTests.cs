using FlashCards.Application.Decks.Commands.CreateDeck;
using FlashCards.Application.Decks.Validators;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using FluentValidation.TestHelper;

namespace FlashCards.Application.Tests.Decks.Validators;

public class CreateDeckCommandValidatorTests
{
    private readonly DeckCommandValidator<CreateDeckCommand> _validator;

    public CreateDeckCommandValidatorTests()
    {
        _validator = new DeckCommandValidator<CreateDeckCommand>();
    }

    private static CreateDeckCommand ValidCreateDeckCommand(Deck? deck = null, DeckCard[]? deckCards = null, DeckChild[]? deckChildren = null)
    {
        var deckId = Guid.NewGuid();

        deck ??= new Deck
        {
            Id = deckId,
            Name = "Deck 1",
            Type = DeckType.Deck,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        deckCards ??=
        [
            new DeckCard
            {
                CardId = Guid.NewGuid(),
                DeckId = deckId,
                Difficulty = CardDifficulty.Easy,
                Position = 0
            }
        ];
        deckChildren ??= [];

        return new CreateDeckCommand(deck, deckCards, deckChildren);
    }

    [Fact]
    public void Rejects_Invalid_Deck_Id()
    {
        var model = ValidCreateDeckCommand();
        model.Deck.Id = Guid.Empty;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Deck.Id);
    }

    [Fact]
    public void Rejects_Invalid_DeckCard()
    {
        var model = ValidCreateDeckCommand();

        model.DeckCards[0].DeckId = Guid.Empty;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor("DeckCards[0].DeckId");
    }

    [Fact]
    public void Rejects_DeckCard_With_Different_DeckId()
    {
        var model = ValidCreateDeckCommand();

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
            new DeckCard
            {
                CardId = cardId,
                DeckId = deckId,
                Difficulty = CardDifficulty.Easy,
                Position = 0
            },
            new DeckCard
            {
                CardId = cardId,
                DeckId = deckId,
                Difficulty = CardDifficulty.Easy,
                Position = 0
            },
        ];

        var model = ValidCreateDeckCommand(null, deckCards);

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.DeckCards);
    }

    [Fact]
    public void Rejects_Invalid_DeckChild()
    {
        var deckId = Guid.NewGuid();

        DeckChild[] deckChildren =
        [
          new DeckChild
          {
              ParentDeckId = deckId,
              ChildDeckId = Guid.Empty
          }  
        ];

        var model = ValidCreateDeckCommand(null, [], deckChildren);

        model.Deck.Id = deckId;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor("DeckChildren[0].ChildDeckId");
    }

    [Fact]
    public void Rejects_DeckChild_With_Different_DeckId()
    {
        DeckChild[] deckChildren =
        [
          new DeckChild
          {
              ParentDeckId = Guid.NewGuid(),
              ChildDeckId = Guid.NewGuid()
          }  
        ];

        var model = ValidCreateDeckCommand(null, [], deckChildren);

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
          new DeckChild
          {
              ParentDeckId = deckId,
              ChildDeckId = childId
          },
          new DeckChild
          {
              ParentDeckId = deckId,
              ChildDeckId = childId
          }  
        ];

        var model = ValidCreateDeckCommand(null, [], deckChildren);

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
          new DeckChild
          {
              ParentDeckId = deckId,
              ChildDeckId = Guid.NewGuid()
          }  
        ];

        var model = ValidCreateDeckCommand(null, [], deckChildren);

        model.Deck.Id = deckId;
        model.Deck.Type = DeckType.Deck;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.DeckChildren);
    }

    [Fact]
    public void Rejects_DeckCards_When_DeckList_Type()
    {
        var model = ValidCreateDeckCommand();

        model.Deck.Type = DeckType.DeckList;

        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.DeckCards);
    }

    [Fact]
    public void Allows_Valid_Create_Deck_Command()
    {
        var model = ValidCreateDeckCommand();

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Allows_Valid_Create_Deck_Command_With_No_Deck_Cards_Or_Deck_Children()
    {
        var model = ValidCreateDeckCommand(null, [], []);

        var result = _validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }
}