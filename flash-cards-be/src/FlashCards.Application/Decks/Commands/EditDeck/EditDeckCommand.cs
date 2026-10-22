
using FlashCards.Application.Decks.DTOs;
using FlashCards.Application.Decks.Interfaces;
using FlashCards.Domain.Entities;
using FreeMediator;

namespace FlashCards.Application.Decks.Commands.EditDeck;

public record EditDeckCommand(Deck Deck, DeckCard[] DeckCards, DeckChild[] DeckChildren) : IRequest<DeckSyncDto?>, IDeckCommand;