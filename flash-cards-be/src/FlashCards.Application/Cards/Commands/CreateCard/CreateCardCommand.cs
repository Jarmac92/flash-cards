using FlashCards.Application.Cards.DTOs;
using FlashCards.Application.Cards.Interfaces;
using FlashCards.Domain.Entities;
using FreeMediator;

namespace FlashCards.Application.Cards.Commands.CreateCard;

public record CreateCardCommand(FlashCard Card, CardBlock[] Blocks, DeckCard[] DeckCards): IRequest<CardSyncDto>, ICardCommand;