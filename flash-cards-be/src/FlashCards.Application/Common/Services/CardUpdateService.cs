using FlashCards.Application.Common.Exceptions;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;

namespace FlashCards.Application.Common.Services;

public class CardUpdateService : ICardUpdateService
{
    private readonly ICardBlockRepository _blockRepository;
    private readonly IDeckCardRepository _deckCardRepository;

    public CardUpdateService(
        ICardBlockRepository blockRepository,
        IDeckCardRepository deckCardRepository
    )
    {
        _blockRepository = blockRepository;
        _deckCardRepository = deckCardRepository;
    }

    public async Task<CardUpdate> UpdateCardEntities(Guid cardId, CardBlock[] blocks, DeckCard[] deckCards, CancellationToken ct)
    {
        var updatedBlocks = new List<CardBlock>(blocks.Length);

        foreach (var requestedBlock in blocks)
        {
            var block = await _blockRepository.EditCardBlockAsync(
                requestedBlock,
                ct);

            if (block is null)
            {
                throw new UpdateFailedException(
                    $"Failed to update blocks for card."
                );
            }

            updatedBlocks.Add(block);
        }
        
        var dbDeckCards = await _deckCardRepository.GetDeckCardsAsync([], [cardId], ct);

        var dbByDeckId = dbDeckCards.ToDictionary(dc => dc.DeckId);
        var requestByDeckId = deckCards.ToDictionary(dc => dc.DeckId);

        var deckCardsToDelete = dbDeckCards
            .Where(dc => !requestByDeckId.ContainsKey(dc.DeckId))
            .ToArray();

        var deckCardsToAdd = deckCards
            .Where(dc => !dbByDeckId.ContainsKey(dc.DeckId))
            .ToArray();

        var deckCardsToEdit = deckCards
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
                cardId,
                [.. deckCardsToDelete.Select(dc => dc.DeckId)],
                ct);

            if (!deleted)
            {
                throw new UpdateFailedException(
                    $"Failed to delete deck cards for card."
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
                    $"Failed to add deck cards for card."
                );
            }
        }

        if (deckCardsToEdit.Length > 0)
        {
            var edited = await _deckCardRepository.EditDeckCardsByCardAsync(
                cardId,
                deckCardsToEdit,
                ct);

            if (edited is null || edited.Length != deckCardsToEdit.Length)
            {
                throw new UpdateFailedException(
                    $"Failed to update deck cards for card."
                );
            }
        }

        return new CardUpdate
        {
            Blocks = [.. updatedBlocks],
            DeckCards = [.. deckCards]
        };
    }
}