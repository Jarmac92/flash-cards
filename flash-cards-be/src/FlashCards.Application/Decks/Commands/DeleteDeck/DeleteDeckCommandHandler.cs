using FlashCards.Application.Decks.Commands.DeleteDeck;
using FlashCards.Application.Decks.DTOs;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using MediatR;

public class DeleteDeckCommandHandler
    : IRequestHandler<DeleteDeckCommand, DeckSyncDto?>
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

    public async Task<DeckSyncDto?> Handle(DeleteDeckCommand request, CancellationToken ct)
    {
        var deck = await _deckRepository.DeleteDeckAsync(request.Id, ct);

        if (deck is null)
        {
            return null;
        }

        SyncChange change = new()
        {
            EntityId = deck.Id,
            EntityType = EntityType.Deck,
            Operation = Operation.Delete,
            ChangedAt = DateTimeOffset.UtcNow
        };

        await _syncRepository.AddSyncChangeAsync(change, ct);

        await _unitOfWork.SaveChangesAsync(ct);

        return new DeckSyncDto
        {
            Deck = deck,
            DeckCards = [],
            Sequence = change.Sequence
        };;
    }
}