using FlashCards.Application.Interfaces;
using FlashCards.Application.Sync.DTOs;
using FreeMediator;

namespace FlashCards.Application.Sync.Queries.GetFullSync;

public sealed class GetFullSyncQueryHandler
    : IRequestHandler<GetFullSyncQuery, FullSyncDto>
{
    private readonly ICardRepository _cardRepository;
    private readonly ICardBlockRepository _blockRepository;
    private readonly IDeckRepository _deckRepository;
    private readonly IDeckCardRepository _deckCardRepository;
    private readonly IDeckChildRepository _deckChildRepository;
    private readonly IProgressRepository _progressRepository;
    private readonly ISyncRepository _syncRepository;

    public GetFullSyncQueryHandler(
        ICardRepository cardRepository,
        ICardBlockRepository blockRepository,
        IDeckRepository deckRepository,
        IDeckCardRepository deckCardRepository,
        IDeckChildRepository deckChildRepository,
        IProgressRepository progressRepository,
        ISyncRepository syncRepository
    )
    {
        _cardRepository = cardRepository;
        _blockRepository = blockRepository;
        _deckRepository = deckRepository;
        _deckCardRepository = deckCardRepository;
        _deckChildRepository = deckChildRepository;
        _progressRepository = progressRepository;
        _syncRepository = syncRepository;
    }

    public async Task<FullSyncDto> Handle(
        GetFullSyncQuery request,
        CancellationToken ct)
    {
        var cards = await _cardRepository.GetAllCardsAsync(ct);
        var blocks = await _blockRepository.GetAllBlocksAsync(ct);
        var decks = await _deckRepository.GetAllDecksAsync(ct);
        var deckCards = await _deckCardRepository.GetAllDeckCardsAsync(ct);
        var deckChildren = await _deckChildRepository.GetAllDeckChildrenAsync(ct);
        var progresses = await _progressRepository.GetAllCardProgressAsync(ct);
        var serverSequence = await _syncRepository.GetLatestSequenceAsync(ct);

        return new FullSyncDto
        {
            Cards = [.. cards],
            Blocks = [.. blocks],
            Decks = [.. decks],
            DeckCards = [.. deckCards],
            DeckChildren = [.. deckChildren],
            CardProgresses = [.. progresses],
            Sequence = serverSequence
        };
    }
}