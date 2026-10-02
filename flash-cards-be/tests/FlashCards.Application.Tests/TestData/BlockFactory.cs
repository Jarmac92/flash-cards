using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;

namespace FlashCards.Application.Tests.TestData;

public static class BlockFactory
{
    public static CardBlock ValidBlock(
        Guid? id = null,
        Guid? cardId = null,
        CardSide? side = null,
        CardBlockType? type = null,
        string? textValue = null,
        Guid? imageId = null
    ) => new()
    {
        Id = id ?? Guid.NewGuid(),
        CardId = cardId ?? Guid.NewGuid(),
        Side = side ?? CardSide.Front,
        Type = type ?? CardBlockType.Text,
        TextValue = textValue ?? "default question",
        ImageId = imageId ?? null
    };
}