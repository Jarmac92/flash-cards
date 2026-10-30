using System.Reflection;
using FlashCards.Application.Interfaces;
using FlashCards.Application.Sync.DTOs;
using FlashCards.Application.Sync.Queries.GetSyncHealth;
using FreeMediator;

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
        var version = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion ?? "Unavailable";

        return new GetSyncHealthResponse
        {
            ServerSequence = serverSequence,
            ServerTime = DateTimeOffset.UtcNow,
            SyncNeeded = serverSequence > request.CurrentSequence,
            Version = version
        };
    }
}