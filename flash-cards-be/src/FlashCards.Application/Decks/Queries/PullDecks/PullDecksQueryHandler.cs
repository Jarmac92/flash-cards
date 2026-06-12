using FlashCards.Application.Decks.DTOs;
using FlashCards.Application.Decks.Queries.PullDecks;
using FlashCards.Application.Interfaces;
using MediatR;

public class PullDecksQueryHandler
    : IRequestHandler<PullDecksQuery, IReadOnlyList<DeckSyncDto>>
{
    private readonly IDeckRepository _deckRepository;

    public PullDecksQueryHandler(
        IDeckRepository deckRepository
    )
    {
        _deckRepository = deckRepository;
    }
    public async Task<IReadOnlyList<DeckSyncDto>> Handle(
        PullDecksQuery request,
        CancellationToken ct)
    {
        var deckIds = request.Ids.ToArray();

        var decks = await _deckRepository.GetDecksAsync(deckIds, ct);

        return decks.Select(deck => new DeckSyncDto
        {
            Deck = deck
        }).ToArray();
    }
}