using FlashCards.Domain.Enums;

namespace FlashCards.Domain.Entities;

public class CardBlock
{
    public Guid Id { get; set; }
    public Guid CardId { get; set; }
    public CardSide Side { get; set; }
    public CardBlockType Type { get; set; }
    public string? TextValue { get; set; }
    public string? BlobValue { get; set; }
    public string? MimeType { get; set; }
}