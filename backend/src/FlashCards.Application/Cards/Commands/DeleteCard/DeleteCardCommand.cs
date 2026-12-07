using FlashCards.Application.Cards.DTOs;
using FlashCards.Application.Common.DTOs;
using FreeMediator;

namespace FlashCards.Application.Cards.Commands.DeleteCard;

public record DeleteCardCommand(DeleteItem[] Items): IRequest<IReadOnlyList<CardSyncDto>>;