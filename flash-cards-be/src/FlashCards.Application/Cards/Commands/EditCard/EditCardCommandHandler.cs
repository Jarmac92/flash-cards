using FlashCards.Application.Cards.Commands.EditCard;
using FlashCards.Application.Cards.DTOs;
using FlashCards.Application.Common.Exceptions;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using MediatR;

public class EditCardCommandHandler
    : IRequestHandler<EditCardCommand, CardSyncDto?>
{
    private readonly ICardRepository _cardRepository;
    private readonly ISyncRepository _syncRepository;
    private readonly ISyncDataService _syncDataService;
    private readonly ICardUpdateService _cardUpdateService;
    private readonly IUnitOfWork _unitOfWork;

    public EditCardCommandHandler(
        ICardRepository cardRepository,
        ISyncRepository syncRepository,
        ISyncDataService syncDataService,
        ICardUpdateService cardUpdateService,
        IUnitOfWork unitOfWork
    )
    {
        _cardRepository = cardRepository;
        _syncRepository = syncRepository;
        _syncDataService = syncDataService;
        _cardUpdateService = cardUpdateService;
        _unitOfWork = unitOfWork;
    }

    public async Task<CardSyncDto?> Handle(EditCardCommand request, CancellationToken ct)
    {
        var card = await _cardRepository.EditCardAsync(request.Card, ct);

        if (card is null)
        {
            return null;
        }

        var updateResult = await _cardUpdateService.UpdateCardEntities(
            card.Id,
            request.Blocks,
            request.DeckCards,
            ct);

        if (updateResult is null)
        {
            return null;
        }

        SyncChange change = new()
        {
            EntityId = card.Id,
            EntityType = EntityType.FlashCard,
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
            var serverCardSync = await _syncDataService.GetCardSyncAsync(request.Card.Id, ct);

            if (serverCardSync is null)
            {
                throw new ConflictException<CardSyncDto?>(
                    "The card was deleted since it was synchronized",
                    null
                );
            }

            throw new ConflictException<CardSyncDto>(
                "The card has changed since it was synchronized.",
                serverCardSync
            );
        }

        return new CardSyncDto
        {
            Card = card,
            Blocks = updateResult.Blocks,
            DeckCards = updateResult.DeckCards,
            Sequence = change.Sequence
        };
    }
}