using FlashCards.Application.Common.DTOs;
using FlashCards.Application.Decks.DTOs;
using MediatR;

namespace FlashCards.Application.Decks.Commands.DeleteDeck;

public record DeleteDeckCommand(DeleteItem[] Items): IRequest<IReadOnlyList<DeckSyncDto>>;