using FlashCards.Domain.Entities;

namespace FlashCards.Application.Decks.Interfaces;

public interface IDeckCommand
{
    Deck Deck { get; }
    DeckCard[] DeckCards { get; }
    DeckChild[] DeckChildren { get; }
}