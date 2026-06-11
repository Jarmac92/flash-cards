using FlashCards.Application.Cards.Commands.DeleteCard;
using FlashCards.Application.Cards.DTOs;
using FlashCards.Application.Interfaces;
using MediatR;

public class DeleteCardCommandHandler
    : IRequestHandler<DeleteCardCommand, CardSyncDto?>
{
    private readonly ICardRepository _cardRepository;
    private readonly ICardBlockRepository _blockRepository;
    private readonly IDeckCardRepository _deckCardRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteCardCommandHandler(
        ICardRepository cardRepository,
        ICardBlockRepository blockRepository,
        IDeckCardRepository deckCardRepository,
        IUnitOfWork unitOfWork
    )
    {
        _cardRepository = cardRepository;
        _blockRepository = blockRepository;
        _deckCardRepository = deckCardRepository;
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

        var cardSync = new CardSyncDto
        {
            Card = card,
            Blocks = [.. blocks],
            DeckCards = [.. deckCards]
        };

        await _unitOfWork.SaveChangesAsync(ct);

        return cardSync;
    }
}