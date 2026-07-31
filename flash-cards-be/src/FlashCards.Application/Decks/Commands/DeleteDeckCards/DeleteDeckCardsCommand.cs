using FlashCards.Application.Decks.DTOs;
using MediatR;

namespace FlashCards.Application.Decks.Commands.DeleteDeckCards;
public record DeleteDeckCardsCommand(Guid[] DeckCardIds, Guid DeckId) : IRequest<DeckSyncDto?>;