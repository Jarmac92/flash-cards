using FlashCards.Application.Cards.Commands.DeleteCard;
using FlashCards.Application.Cards.DTOs;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using MediatR;

public class DeleteCardCommandHandler
    : IRequestHandler<DeleteCardCommand, CardSyncDto?>
{
    private readonly ICardRepository _cardRepository;
    private readonly ICardBlockRepository _blockRepository;
    private readonly IDeckCardRepository _deckCardRepository;
    private readonly ISyncRepository _syncRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteCardCommandHandler(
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

    public async Task<CardSyncDto?> Handle(DeleteCardCommand request, CancellationToken ct)
    {
        var card = await _cardRepository.DeleteCardAsync(request.Id, ct);

        if (card is null)
        {
            return null;
        }

        var blocks = await _blockRepository.GetCardBlocksByCardAsync(request.Id, ct);
        var deckCards = await _deckCardRepository.GetDeckCardsAsync([], [request.Id], ct);

        SyncChange change = new()
        {
            EntityId = card.Id,
            EntityType = EntityType.FlashCard,
            Operation = Operation.Delete,
            ChangedAt = DateTimeOffset.UtcNow
        };

        await _syncRepository.AddSyncChangeAsync(change, ct);

        await _unitOfWork.SaveChangesAsync(ct);

        return new CardSyncDto
        {
            Card = card,
            Blocks = [.. blocks],
            DeckCards = [.. deckCards],
            Sequence = change.Sequence
        };;
    }
}