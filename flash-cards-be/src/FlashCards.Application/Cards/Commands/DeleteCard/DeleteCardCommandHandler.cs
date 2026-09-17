using FlashCards.Application.Cards.Commands.DeleteCard;
using FlashCards.Application.Cards.DTOs;
using FlashCards.Application.Common.Exceptions;
using FlashCards.Application.Decks.DTOs;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using MediatR;

public class DeleteCardCommandHandler
    : IRequestHandler<DeleteCardCommand, IReadOnlyList<CardSyncDto>>
{
    private readonly ICardRepository _cardRepository;
    private readonly ICardBlockRepository _blockRepository;
    private readonly IDeckCardRepository _deckCardRepository;
    private readonly ISyncRepository _syncRepository;
    private readonly ISyncDataService _syncDataService;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteCardCommandHandler(
        ICardRepository cardRepository,
        ICardBlockRepository blockRepository,
        IDeckCardRepository deckCardRepository,
        ISyncRepository syncRepository,
        ISyncDataService syncDataService,
        IUnitOfWork unitOfWork
    )
    {
        _cardRepository = cardRepository;
        _blockRepository = blockRepository;
        _deckCardRepository = deckCardRepository;
        _syncRepository = syncRepository;
        _syncDataService = syncDataService;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<CardSyncDto>> Handle(DeleteCardCommand request, CancellationToken ct)
    {
        var cards = await _cardRepository.DeleteCardsAsync(request.Items, ct);

        if (cards.Count == 0)
        {
            return [];
        }

        var deletedIds = cards.Select(c => c.Id).ToArray();

        var blocks = await _blockRepository.GetCardBlocksAsync(deletedIds, ct);
        var deckCards = await _deckCardRepository.GetDeckCardsAsync([], deletedIds, ct);

        var now = DateTimeOffset.UtcNow;

        var changes = cards.Select(card => new SyncChange
        {
            EntityId = card.Id,
            EntityType = EntityType.FlashCard,
            Operation = Operation.Delete,
            ChangedAt = now
        }).ToList();

        foreach (var change in changes)
        {
            await _syncRepository.AddSyncChangeAsync(change, ct);
        }

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyException)
        {
            var versionDictionary = request.Items.ToDictionary(x => x.Id, x => x.Version);

            var serverSyncs = await _syncDataService.GetCardSyncsAsync([.. versionDictionary.Keys], ct);

            var conflicts = serverSyncs.Where(sync => sync.Card.Version != versionDictionary[sync.Card.Id]).ToList();

            throw new ConflictException<IReadOnlyList<CardSyncDto>>(
                "One or more cards have changed since they were synchronized.",
                conflicts
            );
        }

        return cards.Select(card => new CardSyncDto
        {
            Card = card,
            Blocks = [.. blocks.Where(b => b.CardId == card.Id)],
            DeckCards = [.. deckCards.Where(dc => dc.CardId == card.Id)],
            Sequence = changes.Single(c => c.EntityId == card.Id).Sequence
        }).ToList();
    }
}