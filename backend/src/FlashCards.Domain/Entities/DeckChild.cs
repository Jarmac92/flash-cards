namespace FlashCards.Domain.Entities;

public class DeckChild
{
    public Guid ParentDeckId { get; set; }
    public Guid ChildDeckId { get; set; }
}