using FlashCards.Application.Decks.DTOs;
using FlashCards.Application.Decks.Interfaces;
using FlashCards.Domain.Entities;
using MediatR;

namespace FlashCards.Application.Decks.Commands.CreateDeck;

public record CreateDeckCommand(Deck Deck, DeckCard[] DeckCards, DeckChild[] DeckChildren) : IRequest<DeckSyncDto>, IDeckCommand;