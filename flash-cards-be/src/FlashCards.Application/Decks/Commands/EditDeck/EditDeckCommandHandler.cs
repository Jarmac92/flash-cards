using FlashCards.Application.Decks.Commands.EditDeck;
using FlashCards.Application.Decks.DTOs;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using MediatR;

public class EditDeckCommandHandler
    : IRequestHandler<EditDeckCommand, DeckSyncDto?>
{
    private readonly IDeckRepository _deckRepository;
    private readonly ISyncRepository _syncRepository;
    private readonly IUnitOfWork _unitOfWork;

    public EditDeckCommandHandler(
        IDeckRepository deckRepository,
        ISyncRepository syncRepository,
        IUnitOfWork unitOfWork
    )
    {
        _deckRepository = deckRepository;
        _syncRepository = syncRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<DeckSyncDto?> Handle(EditDeckCommand request, CancellationToken ct)
    {
        var deck = await _deckRepository.EditDeckAsync(request.Deck, ct);

        if (deck is null)
        {
            return null;
        }

        SyncChange change = new()
        {
            EntityId = deck.Id,
            EntityType = EntityType.Deck,
            Operation = Operation.Update,
            ChangedAt = DateTimeOffset.UtcNow
        };

        await _syncRepository.AddSyncChangeAsync(change, ct);

        await _unitOfWork.SaveChangesAsync(ct);

        return new DeckSyncDto
        {
            Deck = deck,
            DeckCards = [],
            Sequence = change.Sequence
        };
    }
}