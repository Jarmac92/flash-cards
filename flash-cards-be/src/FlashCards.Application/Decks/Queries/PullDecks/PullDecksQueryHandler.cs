using FlashCards.Application.Decks.DTOs;
using FlashCards.Application.Decks.Queries.PullDecks;
using FlashCards.Application.Interfaces;
using MediatR;

public class PullDecksQueryHandler
    : IRequestHandler<PullDecksQuery, IReadOnlyList<DeckSyncDto>>
{
    private readonly IDeckRepository _deckRepository;
    private readonly IDeckCardRepository _deckCardRepository;

    public PullDecksQueryHandler(
        IDeckRepository deckRepository,
        IDeckCardRepository deckCardRepository
    )
    {
        _deckRepository = deckRepository;
        _deckCardRepository = deckCardRepository;
    }
    public async Task<IReadOnlyList<DeckSyncDto>> Handle(
        PullDecksQuery request,
        CancellationToken ct)
    {
        var deckIds = request.Ids.ToArray();

        var decks = await _deckRepository.GetDecksAsync(deckIds, ct);
        var deckCards = await _deckCardRepository.GetDeckCardsAsync(deckIds, [], ct);

        var deckCardsByDeckId = deckCards
            .GroupBy(dc => dc.DeckId)
            .ToDictionary(g => g.Key, g => g.ToArray());

        return decks.Select(deck => new DeckSyncDto
        {
            Deck = deck,
            DeckCards = deckCardsByDeckId.TryGetValue(deck.Id, out var cards)
                ? cards
                : []
        }).ToArray();
    }
}