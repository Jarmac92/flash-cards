using FlashCards.Application.Decks.DTOs;
using MediatR;

namespace FlashCards.Application.Decks.Commands.DeleteDeck;

public record DeleteDeckCommand(Guid[] Ids): IRequest<IReadOnlyList<DeckSyncDto>>;