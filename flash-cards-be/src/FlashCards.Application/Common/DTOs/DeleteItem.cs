namespace FlashCards.Application.Common.DTOs;

public record DeleteItem
{
    public DeleteItem(Guid id, long version)
    {
        Id = id;
        Version = version;
    }

    public Guid Id { get; init; }
    public long Version { get; init; }
}