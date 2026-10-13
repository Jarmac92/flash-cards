

using FlashCards.Application.Common.Exceptions;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;

namespace FlashCards.Application.Common.Services;

public class DeckUpdateService : IDeckUpdateService
{
    private readonly IDeckCardRepository _deckCardRepository;
    private readonly IDeckChildRepository _deckChildRepository;

    public DeckUpdateService(
        IDeckCardRepository deckCardRepository,
        IDeckChildRepository deckChildRepository
    )
    {
        _deckCardRepository = deckCardRepository;
        _deckChildRepository = deckChildRepository;
    }

    public async Task<DeckUpdate> UpdateDeckEntities(Guid deckId, DeckCard[] deckCards, DeckChild[] deckChildren, CancellationToken ct)
    {
        var dbDeckCards = await _deckCardRepository.GetDeckCardsAsync([deckId], [], ct);

        var dbByCardId = dbDeckCards.ToDictionary(dc => dc.CardId);
        var requestByCardId = deckCards.ToDictionary(dc => dc.CardId);

        var deckCardsToDelete = dbDeckCards
            .Where(dc => !requestByCardId.ContainsKey(dc.CardId))
            .ToArray();

        var deckCardsToAdd = deckCards
            .Where(dc => !dbByCardId.ContainsKey(dc.CardId))
            .ToArray();

        var deckCardsToEdit = deckCards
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
                deckId,
                [.. deckCardsToDelete.Select(dc => dc.CardId)],
                ct);

            if (!deleted)
            {
                throw new UpdateFailedException(
                    $"Failed to delete deck cards for deck."
                );
            }
        }

        if (deckCardsToAdd.Length > 0)
        {
            var added = await _deckCardRepository.AddDeckCardsAsync(
                deckCardsToAdd,
                ct);

            if (added.Length != deckCardsToAdd.Length)
            {
                throw new UpdateFailedException(
                    $"Failed to add all deck cards for deck."
                );
            }
        }

        if (deckCardsToEdit.Length > 0)
        {
            var edited = await _deckCardRepository.EditDeckCardsByDeckAsync(
                deckId,
                deckCardsToEdit,
                ct);

            if (edited is null || edited.Length != deckCardsToEdit.Length)
            {
                throw new UpdateFailedException(
                    $"Failed to update all deck cards for deck."
                );
            }
        }

        var dbDeckChildren = await _deckChildRepository.GetDeckChildrenAsync(deckId, ct);

        var dbByChildId = dbDeckChildren.ToDictionary(dc => dc.ChildDeckId);
        var requestByChildId = deckChildren.ToDictionary(dc => dc.ChildDeckId);

        var deckChildrenToDelete = dbDeckChildren
            .Where(dc => !requestByChildId.ContainsKey(dc.ChildDeckId))
            .ToArray();

        var deckChildrenToAdd = deckChildren
            .Where(dc => !dbByChildId.ContainsKey(dc.ChildDeckId))
            .ToArray();

        if (deckChildrenToDelete.Length > 0)
        {
            var deleted = await _deckChildRepository.DeleteDeckChildrenAsync(
                deckId,
                [.. deckChildrenToDelete.Select(dc => dc.ChildDeckId)],
                ct);

            if (!deleted)
            {
                throw new UpdateFailedException(
                    $"Failed to delete deck children for deck."
                );
            }
        }

        if (deckChildrenToAdd.Length > 0)
        {
            var added = await _deckChildRepository.AddDeckChildrenAsync(
                deckChildrenToAdd,
                ct);

            if (added.Length != deckChildrenToAdd.Length)
            {
                throw new UpdateFailedException(
                    $"Failed to add all deck children for deck."
                );
            }
        }

        return new DeckUpdate
        {
            DeckCards = [.. deckCards],
            DeckChildren = [.. deckChildren]
        };
    }
}