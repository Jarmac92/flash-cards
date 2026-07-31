using FlashCards.Application.Decks.Commands.DeleteDeck;
using FlashCards.Application.Decks.DTOs;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using MediatR;

public class DeleteDeckCommandHandler
    : IRequestHandler<DeleteDeckCommand, IReadOnlyList<DeckSyncDto>>
{
    private readonly IDeckRepository _deckRepository;
    private readonly ISyncRepository _syncRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteDeckCommandHandler(
        IDeckRepository deckRepository,
        ISyncRepository syncRepository,
        IUnitOfWork unitOfWork
    )
    {
        _deckRepository = deckRepository;
        _syncRepository = syncRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<DeckSyncDto>> Handle(DeleteDeckCommand request, CancellationToken ct)
    {
        var decks = await _deckRepository.DeleteDecksAsync(request.Ids, ct);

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

        await _unitOfWork.SaveChangesAsync(ct);

        return decks.Select(deck => new DeckSyncDto
        {
            Deck = deck,
            DeckCards = [],
            DeckChildren = [],
            Sequence = changes.Single(c => c.EntityId == deck.Id).Sequence
        }).ToList();
    }
}