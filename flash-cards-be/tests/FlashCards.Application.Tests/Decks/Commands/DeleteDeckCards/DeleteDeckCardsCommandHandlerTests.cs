// using FlashCards.Application.Decks.Commands.DeleteDeckCards;
// using FlashCards.Application.Interfaces;
// using FlashCards.Domain.Entities;
// using FlashCards.Domain.Enums;
// using Moq;

// namespace FlashCards.Application.Tests.Decks.Commands.DeleteDeckCards;

// public class DeleteDeckCardsCommandHandlerTests
// {
//     private readonly Mock<IDeckRepository> _deckRepository = new();
//     private readonly Mock<ISyncRepository> _syncRepository = new();
//     private readonly Mock<IDeckCardRepository> _deckCardRepository = new();
//     private readonly Mock<IUnitOfWork> _unitOfWork = new();

//     private DeleteDeckCardsCommandHandler Handler => new(
//         _deckRepository.Object,
//         _deckCardRepository.Object,
//         _syncRepository.Object,
//         _unitOfWork.Object);

//     [Fact]
//     public async Task Should_Delete_Cards()
//     {
//         var deckId = Guid.NewGuid();

//         var deck = new Deck
//         {
//             Id = deckId,
//             Name = "Example Deck"
//         };

//         var deckCardId1 = Guid.NewGuid();
//         var deckCardId2 = Guid.NewGuid();

//         var deckCard1 = new DeckCard
//         {
//             CardId = Guid.NewGuid(),
//             DeckId = deckId
//         };

//         var deckCard2 = new DeckCard
//         {
//             CardId = Guid.NewGuid(),
//             DeckId = deckId
//         };

//         _deckRepository
//             .Setup(x => x.EditDeckAsync(
//                 It.Is<Guid>(d => d == deckId),
//                 It.IsAny<CancellationToken>()))
//             .ReturnsAsync(deck);

//         _deckCardRepository
//             .Setup(x => x.DeleteDeckCardsAsync(
//                 It.Is<Guid>(d => d == deckId),
//                 It.Is<Guid[]>(cardIds =>
//                     cardIds.Length == 2 &&
//                     cardIds[0] == deckCardId1 &&
//                     cardIds[1] == deckCardId2),
//                 It.IsAny<CancellationToken>()
//             )).ReturnsAsync(true);

//         _deckCardRepository
//             .Setup(x => x.GetDeckCardsAsync(
//                 It.Is<Guid[]>(deckIds =>
//                     deckIds.Length == 1 &&
//                     deckIds[0] == deckId),
//                 It.Is<Guid[]>(ids =>
//                     ids.Length == 0),
//                 It.IsAny<CancellationToken>()
//             )).ReturnsAsync([deckCard1, deckCard2]);

//         var sequence = 10L;

//         _syncRepository
//             .Setup(x => x.AddSyncChangeAsync(
//                 It.IsAny<SyncChange>(),
//                 It.IsAny<CancellationToken>()))
//             .Callback<SyncChange, CancellationToken>((change, _) =>
//             {
//                 change.Sequence = sequence;
//             })
//             .Returns(Task.CompletedTask);

//         var command = new DeleteDeckCardsCommand([deckCardId1, deckCardId2], deckId);

//         var result = await Handler.Handle(command, CancellationToken.None);

//         _unitOfWork.Verify(
//             x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
//             Times.Once);

//         _syncRepository.Verify(x => x.AddSyncChangeAsync(
//             It.Is<SyncChange>(change =>
//                 change.EntityId == deck.Id &&
//                 change.EntityType == EntityType.Deck &&
//                 change.Operation == Operation.Update &&
//                 change.ChangedAt != default),
//             It.IsAny<CancellationToken>()),
//             Times.Once);

//         Assert.NotNull(result);
//         Assert.Equal(deck, result.Deck);
//         Assert.NotEmpty(result.DeckCards);
//         Assert.Equal(deckCard1, result.DeckCards[0]);
//         Assert.Equal(deckCard2, result.DeckCards[1]);
//         Assert.Equal(2, result.DeckCards.Length);
//         Assert.Equal(10, result.Sequence);
//     }

//     [Fact]
//     public async Task Should_Return_Null_If_Deck_Not_Found()
//     {
//         var deckId = Guid.NewGuid();

//         var deck = new Deck
//         {
//             Id = deckId,
//             Name = "Example Deck"
//         };

//         var deckCardId1 = Guid.NewGuid();

//         _deckRepository
//             .Setup(x => x.EditDeckAsync(
//                 It.Is<Guid>(d => d == deckId),
//                 It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Deck?)null);

//         var command = new DeleteDeckCardsCommand([deckCardId1], deckId);

//         var result = await Handler.Handle(command, CancellationToken.None);

//         _unitOfWork.Verify(
//             x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
//             Times.Never);

//         _deckCardRepository.Verify(
//             x => x.DeleteDeckCardsAsync(
//                 It.IsAny<Guid>(),
//                 It.IsAny<Guid[]>(),
//                 It.IsAny<CancellationToken>()),
//                 Times.Never
//             );

//         _syncRepository.Verify(x => x.AddSyncChangeAsync(
//             It.IsAny<SyncChange>(),
//             It.IsAny<CancellationToken>()),
//             Times.Never);

//         _deckCardRepository.Verify(
//         x => x.GetDeckCardsAsync(
//             It.IsAny<Guid[]>(),
//             It.IsAny<Guid[]>(),
//             It.IsAny<CancellationToken>()),
//             Times.Never
//         );

//         Assert.Null(result);
//     }

//     [Fact]
//     public async Task Should_Return_Null_If_Deck_Cards_Delete_False()
//     {
//         var deckId = Guid.NewGuid();

//         var deck = new Deck
//         {
//             Id = deckId,
//             Name = "Example Deck"
//         };

//         var deckCardId1 = Guid.NewGuid();

//         _deckRepository
//             .Setup(x => x.EditDeckAsync(
//                 It.Is<Guid>(d => d == deckId),
//                 It.IsAny<CancellationToken>()))
//             .ReturnsAsync(deck);

//         _deckCardRepository
//             .Setup(x => x.DeleteDeckCardsAsync(
//                 It.Is<Guid>(d => d == deckId),
//                 It.Is<Guid[]>(cardIds =>
//                     cardIds.Length == 1 &&
//                     cardIds[0] == deckCardId1),
//                 It.IsAny<CancellationToken>()
//             )).ReturnsAsync(false);

//         var command = new DeleteDeckCardsCommand([deckCardId1], deckId);

//         var result = await Handler.Handle(command, CancellationToken.None);

//         _unitOfWork.Verify(
//             x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
//             Times.Never);

//         _syncRepository.Verify(x => x.AddSyncChangeAsync(
//             It.IsAny<SyncChange>(),
//             It.IsAny<CancellationToken>()),
//             Times.Never);

//         _deckCardRepository.Verify(
//             x => x.GetDeckCardsAsync(
//                 It.IsAny<Guid[]>(),
//                 It.IsAny<Guid[]>(),
//                 It.IsAny<CancellationToken>()),
//                 Times.Never
//             );

//         Assert.Null(result);
//     }
// }