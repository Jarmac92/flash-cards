using FlashCards.Application.Cards.Commands.EditCard;
using FlashCards.Application.Cards.DTOs;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using MediatR;

public class EditCardCommandHandler
    : IRequestHandler<EditCardCommand, CardSyncDto?>
{
    private readonly ICardRepository _cardRepository;
    private readonly ICardBlockRepository _blockRepository;
    private readonly IDeckCardRepository _deckCardRepository;
    private readonly IUnitOfWork _unitOfWork;

    public EditCardCommandHandler(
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

    public async Task<CardSyncDto?> Handle(EditCardCommand request, CancellationToken ct)
    {
        var syncCard = await _cardRepository.EditCardAsync(request.Card, ct);

        if (syncCard is null)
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

        var cardSync = new CardSyncDto
        {
            Card = syncCard,
            Blocks = blocks,
            DeckCards = deckCards
        };

        await _unitOfWork.SaveChangesAsync(ct);

        return cardSync;
    }
}