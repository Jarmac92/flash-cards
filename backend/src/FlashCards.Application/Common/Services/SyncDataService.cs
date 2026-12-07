using FlashCards.Application.Cards.DTOs;
using FlashCards.Application.Decks.DTOs;
using FlashCards.Application.Interfaces;

namespace FlashCards.Application.Common.Services;

public class SyncDataService : ISyncDataService
{
    private readonly ICardRepository _cardRepository;
    private readonly ICardBlockRepository _blockRepository;
    private readonly IDeckRepository _deckRepository;
    private readonly IDeckCardRepository _deckCardRepository;
    private readonly IDeckChildRepository _deckChildRepository;

    public SyncDataService(
        ICardRepository cardRepository,
        ICardBlockRepository blockRepository,
        IDeckRepository deckRepository,
        IDeckCardRepository deckCardRepository,
        IDeckChildRepository deckChildRepository
    )
    {
        _cardRepository = cardRepository;
        _blockRepository = blockRepository;
        _deckRepository = deckRepository;
        _deckCardRepository = deckCardRepository;
        _deckChildRepository = deckChildRepository;
    }

    public async Task<CardSyncDto?> GetCardSyncAsync(Guid cardId, CancellationToken ct)
    {
        var card = await _cardRepository.GetCardAsync(cardId, ct);

        if (card is null)
        {
            return null;
        }

        var blocks = await _blockRepository.GetCardBlocksByCardAsync(cardId, ct);
        var deckCards = await _deckCardRepository.GetDeckCardsAsync([], [cardId], ct);

        return new CardSyncDto
        {
            Card = card,
            Blocks = [.. blocks],
            DeckCards = [.. deckCards]
        };
    }

    public async Task<IReadOnlyList<CardSyncDto>> GetCardSyncsAsync(Guid[] cardIds, CancellationToken ct)
    {
        var cards = await _cardRepository.GetCardsAsync(cardIds, ct);

        if (cards.Count == 0)
        {
            return [];
        }

        var existingIds = cards.Select(c => c.Id).ToArray();

        var blocks = await _blockRepository.GetCardBlocksAsync(existingIds, ct);
        var deckCards = await _deckCardRepository.GetDeckCardsAsync([], existingIds, ct);

        return cards.Select(card => new CardSyncDto
        {
            Card = card,
            Blocks = [.. blocks.Where(b => b.CardId == card.Id)],
            DeckCards = [.. deckCards.Where(dc => dc.CardId == card.Id)]
        }).ToList();
    }

    public async Task<DeckSyncDto?> GetDeckSyncAsync(Guid deckId, CancellationToken ct)
    {
        var deck = await _deckRepository.GetDeckAsync(deckId, ct);

        if (deck is null)
        {
            return null;
        }

        var deckCards = await _deckCardRepository.GetDeckCardsAsync([deckId], [], ct);
        var deckChildren = await _deckChildRepository.GetDeckChildrenAsync(deckId, ct);

        return new DeckSyncDto
        {
            Deck = deck,
            DeckCards = [.. deckCards],
            DeckChildren = [.. deckChildren]
        };
    }

    public async Task<IReadOnlyList<DeckSyncDto>> GetDeckSyncsAsync(Guid[] deckIds, CancellationToken ct)
    {
        var decks = await _deckRepository.GetDecksAsync(deckIds, ct);

        if (decks.Count == 0)
        {
            return [];
        }

        var existingIds = decks.Select(c => c.Id).ToArray();

        var deckCards = await _deckCardRepository.GetDeckCardsAsync(existingIds, [], ct);
        var deckChildren = await _deckChildRepository.GetDeckChildrenMultipleAsync(existingIds, ct);

        return decks.Select(deck => new DeckSyncDto
        {
            Deck = deck,
            DeckCards = [.. deckCards.Where(dc => dc.DeckId == deck.Id)],
            DeckChildren = [.. deckChildren.Where(dc => dc.ParentDeckId == deck.Id)]
        }).ToList();
    }
}