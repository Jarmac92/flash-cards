using FlashCards.Application.Common.Exceptions;
using FlashCards.Application.Decks.Commands.DeleteDeck;
using FlashCards.Application.Decks.DTOs;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using FreeMediator;

public class DeleteDeckCommandHandler
    : IRequestHandler<DeleteDeckCommand, IReadOnlyList<DeckSyncDto>>
{
    private readonly IDeckRepository _deckRepository;
    private readonly ISyncRepository _syncRepository;
    private readonly ISyncDataService _syncDataService;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteDeckCommandHandler(
        IDeckRepository deckRepository,
        ISyncRepository syncRepository,
        ISyncDataService syncDataService,
        IUnitOfWork unitOfWork
    )
    {
        _deckRepository = deckRepository;
        _syncRepository = syncRepository;
        _syncDataService = syncDataService;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<DeckSyncDto>> Handle(DeleteDeckCommand request, CancellationToken ct)
    {
        var decks = await _deckRepository.DeleteDecksAsync(request.Items, ct);

        if (decks.Count == 0)
        {
            return [];
        }

        var deletedIds = decks.Select(c => c.Id).ToArray();

        var now = DateTimeOffset.UtcNow;

        var changes = decks.Select(deck => new SyncChange
        {
            EntityId = deck.Id,
            EntityType = EntityType.Deck,
            Operation = Operation.Delete,
            ChangedAt = now
        }).ToList();

        foreach (var change in changes)
        {
            await _syncRepository.AddSyncChangeAsync(change, ct);
        }

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyException)
        {
            var versionDictionary = request.Items.ToDictionary(x => x.Id, x => x.Version);

            var serverSyncs = await _syncDataService.GetDeckSyncsAsync([.. versionDictionary.Keys], ct);

            var conflicts = serverSyncs.Where(sync => sync.Deck.Version != versionDictionary[sync.Deck.Id]).ToList();

            throw new ConflictException<IReadOnlyList<DeckSyncDto>>(
                "One or more decks have changed since they were synchronized.",
                conflicts
            );
        }

        return decks.Select(deck => new DeckSyncDto
        {
            Deck = deck,
            DeckCards = [],
            DeckChildren = [],
            Sequence = changes.Single(c => c.EntityId == deck.Id).Sequence
        }).ToList();
    }
}