namespace FlashCards.Application.Sync.Queries.GetSyncHealth;

public class GetSyncHealthResponse
{
    public long ServerSequence { get; set; }
    public DateTimeOffset ServerTime { get; set; }
    public bool SyncNeeded { get; set; }
    public required string Version { get; set; }
}