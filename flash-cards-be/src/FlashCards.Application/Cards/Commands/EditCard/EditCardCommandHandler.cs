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
    private readonly ICardBlockRepository _blockRepository;
    private readonly IDeckCardRepository _deckCardRepository;
    private readonly ISyncRepository _syncRepository;
    private readonly ISyncDataService _syncDataService;
    private readonly IUnitOfWork _unitOfWork;

    public EditCardCommandHandler(
        ICardRepository cardRepository,
        ICardBlockRepository blockRepository,
        IDeckCardRepository deckCardRepository,
        ISyncRepository syncRepository,
        ISyncDataService syncDataService,
        IUnitOfWork unitOfWork
    )
    {
        _cardRepository = cardRepository;
        _blockRepository = blockRepository;
        _deckCardRepository = deckCardRepository;
        _syncRepository = syncRepository;
        _syncDataService = syncDataService;
        _unitOfWork = unitOfWork;
    }

    public async Task<CardSyncDto?> Handle(EditCardCommand request, CancellationToken ct)
    {
        var card = await _cardRepository.EditCardAsync(request.Card, ct);

        if (card is null)
        {
            return null;
        }

        var blocks = new List<CardBlock>(request.Blocks.Length);

        foreach (var requestedBlock in request.Blocks)
        {
            var block = await _blockRepository.EditCardBlockAsync(
                requestedBlock,
                ct);

            if (block is null)
            {
                return null;
            }

            blocks.Add(block);
        }

        var dbDeckCards = await _deckCardRepository.GetDeckCardsAsync([], [card.Id], ct);

        var dbByDeckId = dbDeckCards.ToDictionary(dc => dc.DeckId);
        var requestByDeckId = request.DeckCards.ToDictionary(dc => dc.DeckId);

        var deckCardsToDelete = dbDeckCards
            .Where(dc => !requestByDeckId.ContainsKey(dc.DeckId))
            .ToArray();

        var deckCardsToAdd = request.DeckCards
            .Where(dc => !dbByDeckId.ContainsKey(dc.DeckId))
            .ToArray();

        var deckCardsToEdit = request.DeckCards
            .Where(requested =>
                dbByDeckId.TryGetValue(requested.DeckId, out var existing) &&
                (
                    existing.Position != requested.Position ||
                    existing.Difficulty != requested.Difficulty
                ))
            .ToArray();

        if (deckCardsToDelete.Length > 0)
        {
            var deleted = await _deckCardRepository.DeleteDeckCardsByCardAsync(
                card.Id,
                [.. deckCardsToDelete.Select(dc => dc.DeckId)],
                ct);

            if (!deleted)
            {
                return null;
            }
        }

        if (deckCardsToAdd.Length > 0)
        {
            var added = await _deckCardRepository.AddDeckCardsAsync(
                deckCardsToAdd,
                ct);

            if (added.Length != deckCardsToAdd.Length)
            {
                return null;
            }
        }

        if (deckCardsToEdit.Length > 0)
        {
            var edited = await _deckCardRepository.EditDeckCardsByCardAsync(
                card.Id,
                deckCardsToEdit,
                ct);

            if (edited is null || edited.Length != deckCardsToEdit.Length)
            {
                return null;
            }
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
            Blocks = [.. blocks],
            DeckCards = request.DeckCards,
            Sequence = change.Sequence
        };
    }
}