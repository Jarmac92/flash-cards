
using FlashCards.Application.Decks.DTOs;
using FlashCards.Domain.Entities;
using MediatR;

namespace FlashCards.Application.Decks.Commands.EditDeck;

public record EditDeckCommand(Deck Deck) : IRequest<DeckSyncDto?>, IDeckCommand;