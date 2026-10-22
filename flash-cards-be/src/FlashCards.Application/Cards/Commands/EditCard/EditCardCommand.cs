using FlashCards.Application.Cards.DTOs;
using FlashCards.Application.Cards.Interfaces;
using FlashCards.Domain.Entities;
using FreeMediator;

namespace FlashCards.Application.Cards.Commands.EditCard;

public record EditCardCommand(FlashCard Card, CardBlock[] Blocks, DeckCard[] DeckCards): IRequest<CardSyncDto>, ICardCommand;