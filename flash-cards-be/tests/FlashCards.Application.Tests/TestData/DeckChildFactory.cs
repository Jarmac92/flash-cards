using FlashCards.Domain.Entities;

namespace FlashCards.Application.Tests.TestData;

public static class DeckChildFactory
{
    public static DeckChild ValidDeckChild(
        Guid? parentDeckId = null,
        Guid? childDeckId = null
    ) => new()
    {
        ParentDeckId = parentDeckId ?? Guid.NewGuid(),
        ChildDeckId = childDeckId ?? Guid.NewGuid(),
    };
}