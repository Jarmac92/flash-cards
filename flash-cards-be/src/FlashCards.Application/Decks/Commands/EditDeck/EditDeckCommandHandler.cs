using System.Data;
using FlashCards.Application.Common.Exceptions;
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
    private readonly ISyncDataService _syncDataService;
    private readonly IDeckUpdateService _deckUpdateService;
    private readonly IUnitOfWork _unitOfWork;

    public EditDeckCommandHandler(
        IDeckRepository deckRepository,
        ISyncRepository syncRepository,
        ISyncDataService syncDataService,
        IDeckUpdateService deckUpdateService,
        IUnitOfWork unitOfWork
    )
    {
        _deckRepository = deckRepository;
        _syncRepository = syncRepository;
        _syncDataService = syncDataService;
        _deckUpdateService = deckUpdateService;
        _unitOfWork = unitOfWork;
    }

    public async Task<DeckSyncDto?> Handle(EditDeckCommand request, CancellationToken ct)
    {
        var deck = await _deckRepository.EditDeckAsync(request.Deck, ct);

        if (deck is null)
        {
            throw new NotFoundException(
                $"Deck {request.Deck.Name} was not found."
            );
        }

        if (deck.DeletedAt is not null)
        {
            var serverDeckSync = await _syncDataService.GetDeckSyncAsync(request.Deck.Id, ct);

            throw new ConflictException<DeckSyncDto?>(
                "The deck was deleted since it was synchronized",
                serverDeckSync
            );
        }

        var updateResult = await _deckUpdateService.UpdateDeckEntities(
            deck.Id,
            request.DeckCards,
            request.DeckChildren,
            ct);

        SyncChange change = new()
        {
            EntityId = deck.Id,
            EntityType = EntityType.Deck,
            Operation = Operation.Update,
            ChangedAt = DateTimeOffset.UtcNow
        };

        await _syncRepository.AddSyncChangeAsync(change, ct);

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyException)
        {
            var serverDeckSync = await _syncDataService.GetDeckSyncAsync(request.Deck.Id, ct);

            if (serverDeckSync is null)
            {
                throw new NotFoundException(
                    $"Deck {request.Deck.Name} was not found."
                );
            }

            throw new ConflictException<DeckSyncDto>(
                "The deck has changed since it was synchronized.",
                serverDeckSync
            );
        }

        return new DeckSyncDto
        {
            Deck = deck,
            DeckCards = updateResult.DeckCards,
            DeckChildren = updateResult.DeckChildren,
            Sequence = change.Sequence
        };
    }
}