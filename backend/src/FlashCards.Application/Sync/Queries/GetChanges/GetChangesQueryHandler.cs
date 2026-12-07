using FlashCards.Application.Interfaces;
using FlashCards.Application.Sync.DTOs;
using FlashCards.Application.Sync.Queries.GetChanges;
using FreeMediator;

public class GetChangesQueryHandler
    : IRequestHandler<GetChangesQuery, GetChangesResponse>
{
    private readonly ISyncRepository _syncRepository;

    public GetChangesQueryHandler(
        ISyncRepository syncRepository
    )
    {
        _syncRepository = syncRepository;
    }
    public async Task<GetChangesResponse> Handle(
        GetChangesQuery request,
        CancellationToken ct)
    {
        var canSync = await _syncRepository.CanSyncFromSequenceAsync(
            request.CurrentSequence,
            ct);

        if (!canSync)
        {
            return new GetChangesResponse
            {
                Changes = [],
                NeedFullSync = true
            };
        }

        var changes = await _syncRepository.GetChangesFromSequenceAsync(
            request.CurrentSequence,
            ct);

        return new GetChangesResponse
        {
            Changes = changes,
            NeedFullSync = false
        };
    }
}