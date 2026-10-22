using FlashCards.Application.Cards.Commands.CreateCard;
using FlashCards.Application.Cards.DTOs;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using FreeMediator;

public class CreateCardCommandHandler
    : IRequestHandler<CreateCardCommand, CardSyncDto>
{
    private readonly ICardRepository _cardRepository;
    private readonly ICardBlockRepository _blockRepository;
    private readonly IDeckCardRepository _deckCardRepository;
    private readonly ISyncRepository _syncRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateCardCommandHandler(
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

    public async Task<CardSyncDto> Handle(CreateCardCommand request, CancellationToken ct)
    {
        var card = await _cardRepository.AddCardAsync(request.Card, ct);
        var blocks = await _blockRepository.AddCardBlocksAsync(request.Blocks, ct);

        DeckCard[] deckCards = [];

        if (request.DeckCards.Length > 0)
        {
            deckCards = await _deckCardRepository.AddDeckCardsAsync(request.DeckCards, ct);
        }

        SyncChange change = new()
        {
            EntityId = card.Id,
            EntityType = EntityType.FlashCard,
            Operation = Operation.Create,
            ChangedAt = DateTimeOffset.UtcNow
        };

        await _syncRepository.AddSyncChangeAsync(change, ct);

        await _unitOfWork.SaveChangesAsync(ct);

        return new CardSyncDto
        {
            Card = card,
            Blocks = blocks,
            DeckCards = deckCards,
            Sequence = change.Sequence
        };
    }
}