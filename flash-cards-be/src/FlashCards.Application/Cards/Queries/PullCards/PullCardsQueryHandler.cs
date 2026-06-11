using FlashCards.Application.Cards.DTOs;
using FlashCards.Application.Cards.Queries.PullCards;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using MediatR;

public class PullCardsQueryHandler
    : IRequestHandler<PullCardsQuery, IReadOnlyList<CardSyncDto>>
{
    private readonly ICardRepository _cardRepository;
    private readonly ICardBlockRepository _blockRepository;
    private readonly IDeckCardRepository _deckCardRepository;

    public PullCardsQueryHandler(
        ICardRepository cardRepository,
        ICardBlockRepository blockRepository,
        IDeckCardRepository deckCardRepository
    )
    {
        _cardRepository = cardRepository;
        _blockRepository = blockRepository;
        _deckCardRepository = deckCardRepository;
    }
    public async Task<IReadOnlyList<CardSyncDto>> Handle(
        PullCardsQuery request,
        CancellationToken ct)
    {
        var cardIds = request.Ids.ToArray();
        var deckIds = request.DeckIds.ToArray();

        var cards = await _cardRepository.GetCardsAsync(cardIds, ct);
        var blocks = await _blockRepository.GetCardBlocksAsync(cardIds, ct);
        
        IReadOnlyList<DeckCard> deckCards = [];

        if (request.DeckIds.Count > 0)
        {
            deckCards = await _deckCardRepository.GetDeckCardsAsync(deckIds, cardIds, ct);
        }

        var blocksByCardId = blocks
            .GroupBy(x => x.CardId)
            .ToDictionary(x => x.Key, x => x.ToArray());

        var deckCardsByCardId = deckCards
            .GroupBy(x => x.CardId)
            .ToDictionary(x => x.Key, x => x.ToArray());

        return cards.Select(card => new CardSyncDto
        {
            Card = card,
            Blocks = blocksByCardId.GetValueOrDefault(card.Id) ?? [],
            DeckCards = deckCardsByCardId.GetValueOrDefault(card.Id) ?? []
        }).ToArray();
    }
}