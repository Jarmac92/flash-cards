using FlashCards.Domain.Entities;

namespace FlashCards.Application.Decks.Interfaces;

public interface IDeckCardCommand
{
    DeckCard[] DeckCards { get; }
    Guid DeckId { get; }
}