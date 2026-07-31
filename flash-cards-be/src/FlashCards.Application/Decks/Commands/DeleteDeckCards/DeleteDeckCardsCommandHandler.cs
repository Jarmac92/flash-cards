// using FlashCards.Application.Decks.DTOs;
// using FlashCards.Application.Interfaces;
// using FlashCards.Domain.Entities;
// using FlashCards.Domain.Enums;
// using MediatR;

// namespace FlashCards.Application.Decks.Commands.DeleteDeckCards;
// public class DeleteDeckCardsCommandHandler
//     : IRequestHandler<DeleteDeckCardsCommand, DeckSyncDto?>
// {
//     private readonly IDeckRepository _deckRepository;
//     private readonly IDeckCardRepository _deckCardRepository;
//     private readonly ISyncRepository _syncRepository;
//     private readonly IUnitOfWork _unitOfWork;

//     public DeleteDeckCardsCommandHandler(
//         IDeckRepository deckRepository,
//         IDeckCardRepository deckCardRepository,
//         ISyncRepository syncRepository,
//         IUnitOfWork unitOfWork
//     )
//     {
//         _deckRepository = deckRepository;
//         _deckCardRepository = deckCardRepository;
//         _syncRepository = syncRepository;
//         _unitOfWork = unitOfWork;
//     } 

//     public async Task<DeckSyncDto?> Handle(DeleteDeckCardsCommand request, CancellationToken ct)
//     {
//         var deck = await _deckRepository.EditDeckAsync(request.DeckId, ct);

//         if (deck is null)
//         {
//             return null;
//         }

//         var deleted = await _deckCardRepository.DeleteDeckCardsAsync(request.DeckId, request.DeckCardIds, ct);

//         if (!deleted)
//         {
//             return null;
//         }

//         SyncChange change = new()
//         {
//             EntityId = deck.Id,
//             EntityType = EntityType.Deck,
//             Operation = Operation.Update,
//             ChangedAt = DateTimeOffset.UtcNow
//         };

//         await _syncRepository.AddSyncChangeAsync(change, ct);

//         await _unitOfWork.SaveChangesAsync(ct);

//         var deckCards = await _deckCardRepository.GetDeckCardsAsync([deck.Id],[],ct);

//         return new DeckSyncDto
//         {
//             Deck = deck,
//             DeckCards = [.. deckCards],
//             Sequence = change.Sequence
//         };
//     }
// }