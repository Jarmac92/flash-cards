using FlashCards.Application.Common.DTOs;

namespace FlashCards.Api.Decks.DTOs;

public class DeleteDeckRequest
{
    public DeleteItem[] Items { get; set; } = [];
}