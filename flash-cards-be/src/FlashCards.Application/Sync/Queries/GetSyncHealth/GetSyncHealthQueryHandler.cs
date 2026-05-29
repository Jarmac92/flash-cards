using FlashCards.Application.Interfaces;
using FlashCards.Application.Sync.Queries.GetSyncHealth;
using MediatR;

public class GetSyncHealthQueryHandler
    : IRequestHandler<GetSyncHealthQuery, GetSyncHealthResponse>
{
    private readonly ISyncRepository _syncRepository;

    public GetSyncHealthQueryHandler(
        ISyncRepository syncRepository
    )
    {
        _syncRepository = syncRepository;
    }
    public async Task<GetSyncHealthResponse> Handle(
        GetSyncHealthQuery request,
        CancellationToken ct)
    {
        var serverSequence = await _syncRepository.GetLatestSequenceAsync(ct);

        return new GetSyncHealthResponse
        {
            ServerSequence = serverSequence,
            ServerTime = DateTimeOffset.UtcNow,
            SyncNeeded = serverSequence > request.CurrentSequence
        };
    }
}