using FlashCards.Application.Decks.DTOs;
using FlashCards.Application.Decks.Queries.PullDecks;
using FlashCards.Application.Interfaces;
using MediatR;

public class PullDecksQueryHandler
    : IRequestHandler<PullDecksQuery, IReadOnlyList<DeckSyncDto>>
{
    private readonly IDeckRepository _deckRepository;
    private readonly IDeckCardRepository _deckCardRepository;
    private readonly IDeckChildRepository _deckChildRepository;

    public PullDecksQueryHandler(
        IDeckRepository deckRepository,
        IDeckCardRepository deckCardRepository,
        IDeckChildRepository deckChildRepository
    )
    {
        _deckRepository = deckRepository;
        _deckCardRepository = deckCardRepository;
        _deckChildRepository = deckChildRepository;
    }
    public async Task<IReadOnlyList<DeckSyncDto>> Handle(
        PullDecksQuery request,
        CancellationToken ct)
    {
        var deckIds = request.Ids.ToArray();

        var decks = await _deckRepository.GetDecksAsync(deckIds, ct);
        var deckCards = await _deckCardRepository.GetDeckCardsAsync(deckIds, [], ct);
        var deckChildren = await _deckChildRepository.GetDeckChildrenMultipleAsync(deckIds, ct);

        var deckCardsByDeckId = deckCards
            .GroupBy(dc => dc.DeckId)
            .ToDictionary(g => g.Key, g => g.ToArray());

        var deckChildrenByDeckId = deckChildren
            .GroupBy(dc => dc.ParentDeckId)
            .ToDictionary(g => g.Key, g => g.ToArray());

        return decks.Select(deck => new DeckSyncDto
        {
            Deck = deck,
            DeckCards = deckCardsByDeckId.TryGetValue(deck.Id, out var cards)
                ? cards
                : [],
            DeckChildren = deckChildrenByDeckId.TryGetValue(deck.Id, out var children)
                ? children
                : []
        }).ToArray();
    }
}