using System.Data;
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
    private readonly IDeckCardRepository _deckCardRepository;
    private readonly IDeckChildRepository _deckChildRepository;
    private readonly ISyncRepository _syncRepository;
    private readonly IUnitOfWork _unitOfWork;

    public EditDeckCommandHandler(
        IDeckRepository deckRepository,
        IDeckCardRepository deckCardRepository,
        IDeckChildRepository deckChildRepository,
        ISyncRepository syncRepository,
        IUnitOfWork unitOfWork
    )
    {
        _deckRepository = deckRepository;
        _deckCardRepository = deckCardRepository;
        _deckChildRepository = deckChildRepository;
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

        var dbDeckCards = await _deckCardRepository.GetDeckCardsAsync([deck.Id], [], ct);

        var dbByCardId = dbDeckCards.ToDictionary(dc => dc.CardId);
        var requestByCardId = request.DeckCards.ToDictionary(dc => dc.CardId);

        var deckCardsToDelete = dbDeckCards
            .Where(dc => !requestByCardId.ContainsKey(dc.CardId))
            .ToArray();

        var deckCardsToAdd = request.DeckCards
            .Where(dc => !dbByCardId.ContainsKey(dc.CardId))
            .ToArray();

        var deckCardsToEdit = request.DeckCards
            .Where(requested =>
                dbByCardId.TryGetValue(requested.CardId, out var existing) &&
                (
                    existing.Position != requested.Position ||
                    existing.Difficulty != requested.Difficulty
                ))
            .ToArray();

        if (deckCardsToDelete.Length > 0)
        {
            var deleted = await _deckCardRepository.DeleteDeckCardsByDeckAsync(
                deck.Id,
                [.. deckCardsToDelete.Select(dc => dc.CardId)],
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
            var edited = await _deckCardRepository.EditDeckCardsByDeckAsync(
                deck.Id,
                deckCardsToEdit,
                ct);

            if (edited is null || edited.Length != deckCardsToEdit.Length)
            {
                return null;
            }
        }

        var dbDeckChildren = await _deckChildRepository.GetDeckChildrenAsync(deck.Id, ct);

        var dbByChildId = dbDeckChildren.ToDictionary(dc => dc.ChildDeckId);
        var requestByChildId = request.DeckChildren.ToDictionary(dc => dc.ChildDeckId);

        var deckChildrenToDelete = dbDeckChildren
            .Where(dc => !requestByChildId.ContainsKey(dc.ChildDeckId))
            .ToArray();

        var deckChildrenToAdd = request.DeckChildren
            .Where(dc => !dbByChildId.ContainsKey(dc.ChildDeckId))
            .ToArray();

        if (deckChildrenToDelete.Length > 0)
        {
            var deleted = await _deckChildRepository.DeleteDeckChildrenAsync(
                deck.Id,
                [.. deckChildrenToDelete.Select(dc => dc.ChildDeckId)],
                ct);

            if (!deleted)
            {
                return null;
            }
        }

        if (deckChildrenToAdd.Length > 0)
        {
            var added = await _deckChildRepository.AddDeckChildrenAsync(
                deckChildrenToAdd,
                ct);

            if (added.Length != deckChildrenToAdd.Length)
            {
                return null;
            }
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
            DeckCards = request.DeckCards,
            DeckChildren = request.DeckChildren,
            Sequence = change.Sequence
        };
    }
}