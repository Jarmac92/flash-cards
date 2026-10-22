using FlashCards.Application.Decks.Commands.CreateDeck;
using FlashCards.Application.Decks.DTOs;
using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using FlashCards.Domain.Enums;
using FreeMediator;

public class CreateDeckCommandHandler
    : IRequestHandler<CreateDeckCommand, DeckSyncDto>
{
    private readonly IDeckRepository _deckRepository;
    private readonly IDeckCardRepository _deckCardRepository;
    private readonly IDeckChildRepository _deckChildRepository;
    private readonly ISyncRepository _syncRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateDeckCommandHandler(
        IDeckRepository deckRepository,
        IDeckCardRepository deckCardRepository,
        IDeckChildRepository deckChildRepository,
        ISyncRepository syncRepository,
        IUnitOfWork unitOfWork
    )
    {
        _deckRepository = deckRepository;
        _deckCardRepository = deckCardRepository;
        _deckChildRepository = deckChildRepository;
        _syncRepository = syncRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<DeckSyncDto> Handle(CreateDeckCommand request, CancellationToken ct)
    {
        var deck = await _deckRepository.AddDeckAsync(request.Deck, ct);

        DeckCard[] deckCards = [];

        if (request.DeckCards.Length > 0)
        {
            deckCards = await _deckCardRepository.AddDeckCardsAsync(request.DeckCards, ct);
        }

        DeckChild[] deckChildren = [];

        if (request.DeckChildren.Length > 0)
        {
            deckChildren = await _deckChildRepository.AddDeckChildrenAsync(request.DeckChildren, ct);
        }

        SyncChange change = new()
        {
            EntityId = deck.Id,
            EntityType = EntityType.Deck,
            Operation = Operation.Create,
            ChangedAt = DateTimeOffset.UtcNow
        };

        await _syncRepository.AddSyncChangeAsync(change, ct);

        await _unitOfWork.SaveChangesAsync(ct);

        return new DeckSyncDto
        {
            Deck = deck,
            DeckCards = deckCards,
            DeckChildren = deckChildren,
            Sequence = change.Sequence
        };
    }
}