using FlashCards.Application.Decks.DTOs;
using FlashCards.Application.Decks.Interfaces;
using FlashCards.Domain.Entities;
using MediatR;

namespace FlashCards.Application.Decks.Commands.AddDeckCards;

public record AddDeckCardsCommand(DeckCard[] DeckCards, Guid DeckId) : IRequest<DeckSyncDto?>, IDeckCardCommand;