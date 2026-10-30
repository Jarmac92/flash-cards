using FlashCards.Application.Common.DTOs;

namespace FlashCards.Api.Cards.DTOs;

public class DeleteCardRequest
{
    public DeleteItem[] Items { get; set; } = [];
}