using FlashCards.Application.Decks.DTOs;
using MediatR;

namespace FlashCards.Application.Decks.Commands.DeleteDeck;

public record DeleteDeckCommand(Guid Id): IRequest<DeckSyncDto?>;