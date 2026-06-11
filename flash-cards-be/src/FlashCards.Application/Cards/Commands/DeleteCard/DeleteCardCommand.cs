using FlashCards.Application.Cards.DTOs;
using FlashCards.Application.Cards.Interfaces;
using FlashCards.Domain.Entities;
using MediatR;

namespace FlashCards.Application.Cards.Commands.DeleteCard;

public record DeleteCardCommand(Guid Id): IRequest<CardSyncDto?>;