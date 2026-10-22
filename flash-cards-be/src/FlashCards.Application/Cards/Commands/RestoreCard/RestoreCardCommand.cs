using FlashCards.Application.Cards.DTOs;
using FlashCards.Application.Cards.Interfaces;
using FlashCards.Domain.Entities;
using FreeMediator;

namespace FlashCards.Application.Cards.Commands.RestoreCard;

public record RestoreCardCommand(FlashCard Card, CardBlock[] Blocks, DeckCard[] DeckCards): IRequest<CardSyncDto>, ICardCommand;