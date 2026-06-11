using FlashCards.Application.Cards.Commands.EditCard;
using FlashCards.Application.Cards.DTOs;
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
    private readonly IUnitOfWork _unitOfWork;

    public EditCardCommandHandler(
        ICardRepository cardRepository,
        ICardBlockRepository blockRepository,
        IDeckCardRepository deckCardRepository,
        ISyncRepository syncRepository,
        IUnitOfWork unitOfWork
    )
    {
        _cardRepository = cardRepository;
        _blockRepository = blockRepository;
        _deckCardRepository = deckCardRepository;
        _syncRepository = syncRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<CardSyncDto?> Handle(EditCardCommand request, CancellationToken ct)
    {
        var card = await _cardRepository.EditCardAsync(request.Card, ct);

        if (card is null)
        {
            return null;
        }

        var blockTasks = request.Blocks
            .Select(block => _blockRepository.EditCardBlockAsync(block, ct));

        var blockResults = await Task.WhenAll(blockTasks);

        if (blockResults.Any(x => x is null))
        {
            return null;
        }

        var blocks = blockResults
            .Cast<CardBlock>()
            .ToArray();

        DeckCard[] deckCards = [];

        if (request.DeckCards.Length > 0)
        {
            var deckCardResults = await Task.WhenAll(
                request.DeckCards.Select(deckCard =>
                    _deckCardRepository.EditDeckCardAsync(deckCard, ct)));

            if (deckCardResults.Any(x => x is null))
            {
                return null;
            }

            deckCards = deckCardResults
                .Cast<DeckCard>()
                .ToArray();
        }

        SyncChange change = new()
        {
            EntityId = card.Id,
            EntityType = EntityType.FlashCard,
            Operation = Operation.Update,
            ChangedAt = DateTimeOffset.UtcNow
        };

        await _syncRepository.AddSyncChangeAsync(change, ct);

        await _unitOfWork.SaveChangesAsync(ct);

        var cardSync = new CardSyncDto
        {
            Card = card,
            Blocks = blocks,
            DeckCards = deckCards,
            Sequence = change.Sequence
        };

        return cardSync;
    }
}