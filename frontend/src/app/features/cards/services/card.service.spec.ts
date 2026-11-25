import { TestBed } from '@angular/core/testing';
import { of, firstValueFrom, from } from 'rxjs';
import { createBlock, createCard, createCardRequest, createDeckCard } from '../../../../test/factories';
import {
  createMockSyncService,
  createMockDbService,
  createMockHttpService,
  createMockLocalStateService,
} from '../../../../test/mocks';
import { DbService, HttpService, LocalStateService, SyncService } from '../../../core/services';
import { CardService } from './card.service';
import { DeleteItem } from '../../../core/models';

describe('CardService', () => {
  let service: CardService;
  let sync: ReturnType<typeof createMockSyncService>;
  let db: ReturnType<typeof createMockDbService>;
  let http: ReturnType<typeof createMockHttpService>;
  let localState: ReturnType<typeof createMockLocalStateService>;

  const mockCard = createCard();
  const mockBlocks = [createBlock({cardId: mockCard.id}), createBlock({cardId: mockCard.id, side: 'Back'})]
  const mockCardRequest = createCardRequest({card: mockCard, blocks: mockBlocks, deckCards: [createDeckCard({cardId: mockCard.id})]});
  const mockCardRequestEmptyDeckCards = createCardRequest();
  const mockDeckCard = createDeckCard();

  beforeEach(() => {
    db = createMockDbService();
    sync = createMockSyncService();
    http = createMockHttpService();
    localState = createMockLocalStateService();

    TestBed.configureTestingModule({
      providers: [
        CardService,
        { provide: DbService, useValue: db },
        { provide: HttpService, useValue: http },
        { provide: SyncService, useValue: sync },
        { provide: LocalStateService, useValue: localState },
      ],
    });
    service = TestBed.inject(CardService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('gets card name from local state', () => {
    localState.getCardName.mockReturnValue(mockCard.name);

    const result = service.getName(mockCard.id);

    expect(localState.getCardName).toHaveBeenCalledWith(mockCard.id);

    expect(result).toEqual(mockCard.name);
  });

  it('gets card deleted status from local state', () => {
    localState.decksAssignedToCard.mockReturnValue('Card Deck Name');

    const result = service.decksAssignedToCard(mockCard.id);

    expect(localState.decksAssignedToCard).toHaveBeenCalledWith(mockCard.id);

    expect(result).toEqual('Card Deck Name');
  });

  it('gets deck names for card from local state', () => {
    localState.cardDeleted.mockReturnValue(false);

    const result = service.cardDeleted(mockCard.id);

    expect(localState.cardDeleted).toHaveBeenCalledWith(mockCard.id);

    expect(result).toEqual(false);
  });

  it('adds a card, blocks, deck cards, refreshes, and queues sync service', async () => {
    localState.getCard.mockReturnValue(mockCard);
    localState.getBlocks.mockReturnValue(mockBlocks);

    await firstValueFrom(service.add(mockCardRequest));

    expect(db.tx.add).toHaveBeenCalledWith('cards', mockCardRequest.card);
    expect(db.tx.bulkAdd).toHaveBeenCalledWith('blocks', mockCardRequest.blocks);
    expect(db.tx.bulkAdd).toHaveBeenCalledWith('deckCards', mockCardRequest.deckCards);

    expect(db.tx.add).toHaveBeenCalledWith(
      'queue',
      expect.objectContaining({
        method: 'POST',
        path: 'card/create',
        payload: mockCardRequest,
        queueStatus: 'Pending',
      }),
    );

    expect(service.getCard(mockCard.id)).toEqual(mockCard);
    expect(service.getBlocks(mockCard.id)).toEqual(mockBlocks);
  });

  it('queues sync even when adding a card without deck cards', async () => {
    await firstValueFrom(service.add(mockCardRequestEmptyDeckCards));

    expect(db.tx.bulkAdd).not.toHaveBeenCalledWith('deckCards', []);

    expect(db.tx.add).toHaveBeenCalledWith(
      'queue',
      expect.objectContaining({
        method: 'POST',
        path: 'card/create',
        payload: mockCardRequestEmptyDeckCards,
      }),
    );
  });

  it('puts card changes and queues edit sync', async () => {
    localState.getDeckCardsByCard.mockReturnValue([mockDeckCard]);

    localState.getCard.mockReturnValue(mockCard);
    localState.getBlocks.mockReturnValue(mockBlocks);

    await firstValueFrom(service.edit(mockCardRequest));

    expect(db.tx.put).toHaveBeenCalledWith('cards', mockCardRequest.card);
    expect(db.tx.bulkPut).toHaveBeenCalledWith('blocks', mockCardRequest.blocks);

    expect(db.tx.add).toHaveBeenCalledWith(
      'queue',
      expect.objectContaining({
        method: 'PATCH',
        path: 'card/edit',
        payload: mockCardRequest,
        queueStatus: 'Pending',
      }),
    );

    expect(service.getCard(mockCard.id)).toEqual(mockCard);
    expect(service.getBlocks(mockCard.id)).toEqual(mockBlocks);
  });

  it('queues edit sync when there are no deck cards', async () => {
    await firstValueFrom(service.edit(mockCardRequestEmptyDeckCards));

    expect(db.tx.bulkDelete).not.toHaveBeenCalled();

    expect(db.tx.add).toHaveBeenCalledWith(
      'queue',
      expect.objectContaining({
        method: 'PATCH',
        path: 'card/edit',
        payload: mockCardRequestEmptyDeckCards,
      }),
    );
  });

  it('soft deletes card locally and queues delete sync', async () => {
    const deletedCard = createCard({
      deletedAt: undefined,
    });

    await firstValueFrom(service.delete([deletedCard]));

    expect(db.tx.bulkPut).toHaveBeenCalledWith(
      'cards',
      expect.arrayContaining([
        expect.objectContaining({
          id: deletedCard.id,
          deletedAt: expect.any(Date),
        }),
      ]),
    );

    expect(db.tx.add).toHaveBeenCalledWith(
      "queue",
      expect.objectContaining({
        method: 'PATCH',
        path: 'card/delete',
        payload: { items: [new DeleteItem(deletedCard.id, deletedCard.version)] },
        queueStatus: 'Pending',
      }),
    );
  });
});
