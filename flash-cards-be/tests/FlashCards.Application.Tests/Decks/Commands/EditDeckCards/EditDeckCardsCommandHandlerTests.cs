// using FlashCards.Application.Decks.Commands.EditDeckCards;
// using FlashCards.Application.Interfaces;
// using FlashCards.Domain.Entities;
// using FlashCards.Domain.Enums;
// using Moq;

// namespace FlashCards.Application.Tests.Decks.Commands.EditDeckCards;

// public class EditDeckCardsCommandHandlerTests
// {
//     private readonly Mock<IDeckRepository> _deckRepository = new();
//     private readonly Mock<ISyncRepository> _syncRepository = new();
//     private readonly Mock<IDeckCardRepository> _deckCardRepository = new();
//     private readonly Mock<IUnitOfWork> _unitOfWork = new();

//     private EditDeckCardsCommandHandler Handler => new(
//         _deckRepository.Object,
//         _deckCardRepository.Object,
//         _syncRepository.Object,
//         _unitOfWork.Object);

//     [Fact]
//     public async Task Should_Edit_Cards()
//     {
//         var deckId = Guid.NewGuid();

//         var deck = new Deck
//         {
//             Id = deckId,
//             Name = "Example Deck"
//         };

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
//             .Setup(x => x.EditDeckCardsAsync(
//                 It.Is<Guid>(d => d == deckId),
//                 It.Is<DeckCard[]>(cards =>
//                     cards.Length == 2 &&
//                     cards[0] == deckCard1 &&
//                     cards[1] == deckCard2),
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

//         var command = new EditDeckCardsCommand([deckCard1, deckCard2], deckId);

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

//         var deckCard1 = new DeckCard
//         {
//             CardId = Guid.NewGuid(),
//             DeckId = deckId
//         };

//         _deckRepository
//             .Setup(x => x.EditDeckAsync(
//                 It.Is<Guid>(d => d == deckId),
//                 It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Deck?)null);

//         var command = new EditDeckCardsCommand([deckCard1], deckId);

//         var result = await Handler.Handle(command, CancellationToken.None);

//         _unitOfWork.Verify(
//             x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
//             Times.Never);

//         _deckCardRepository.Verify(
//             x => x.EditDeckCardsAsync(
//                 It.IsAny<Guid>(),
//                 It.IsAny<DeckCard[]>(),
//                 It.IsAny<CancellationToken>()),
//                 Times.Never
//             );

//         _syncRepository.Verify(x => x.AddSyncChangeAsync(
//             It.IsAny<SyncChange>(),
//             It.IsAny<CancellationToken>()),
//             Times.Never);

//         Assert.Null(result);
//     }

//     [Fact]
//     public async Task Should_Return_Null_If_Deck_Cards_Not_Found()
//     {
//         var deckId = Guid.NewGuid();

//         var deck = new Deck
//         {
//             Id = deckId,
//             Name = "Example Deck"
//         };

//         var deckCard1 = new DeckCard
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
//             .Setup(x => x.EditDeckCardsAsync(
//                 It.Is<Guid>(d => d == deckId),
//                 It.Is<DeckCard[]>(cards =>
//                     cards.Length == 1 &&
//                     cards[0] == deckCard1),
//                 It.IsAny<CancellationToken>()
//             )).ReturnsAsync((DeckCard[]?)null);

//         var command = new EditDeckCardsCommand([deckCard1], deckId);

//         var result = await Handler.Handle(command, CancellationToken.None);

//         _unitOfWork.Verify(
//             x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
//             Times.Never);

//         _syncRepository.Verify(x => x.AddSyncChangeAsync(
//             It.IsAny<SyncChange>(),
//             It.IsAny<CancellationToken>()),
//             Times.Never);

//         Assert.Null(result);
//     }
// }