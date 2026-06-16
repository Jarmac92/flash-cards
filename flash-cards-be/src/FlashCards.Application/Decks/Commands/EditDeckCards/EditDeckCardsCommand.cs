
using FlashCards.Application.Decks.DTOs;
using FlashCards.Application.Decks.Interfaces;
using FlashCards.Domain.Entities;
using MediatR;

namespace FlashCards.Application.Decks.Commands.EditDeckCards;
public record EditDeckCardsCommand(DeckCard[] DeckCards, Guid DeckId) : IRequest<DeckSyncDto?>, IDeckCardCommand;