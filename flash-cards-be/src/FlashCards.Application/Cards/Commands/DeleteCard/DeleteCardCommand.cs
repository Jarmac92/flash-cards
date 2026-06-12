using FlashCards.Application.Cards.DTOs;
using MediatR;

namespace FlashCards.Application.Cards.Commands.DeleteCard;

public record DeleteCardCommand(Guid Id): IRequest<CardSyncDto?>;