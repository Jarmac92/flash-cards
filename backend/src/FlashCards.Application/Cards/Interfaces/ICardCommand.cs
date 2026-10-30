using FlashCards.Domain.Entities;

namespace FlashCards.Application.Cards.Interfaces;

public interface ICardCommand
{
    FlashCard Card { get; }
    CardBlock[] Blocks { get; }
    DeckCard[] DeckCards { get; }
}