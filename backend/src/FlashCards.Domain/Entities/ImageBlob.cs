namespace FlashCards.Domain.Entities;

public class ImageBlob
{
    public Guid Id { get; set; }
    public string MimeType { get; set; } = string.Empty;
    public byte[] Data { get; set; } = [];
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}