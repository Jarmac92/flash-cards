import { TestBed } from '@angular/core/testing';
import { of, firstValueFrom, from } from 'rxjs';
import {
  mockCard,
  mockBlocks,
  mockCardRequest,
  mockCardRequestEmptyDeckCards,
  mockDeckCard1,
} from '../../../../test/data';
import { createCard } from '../../../../test/factories';
import {
  createMockSyncService,
  createMockDbService,
  createMockHttpService,
  createMockLocalStateService,
} from '../../../../test/mocks';
import { DbService, HttpService, LocalStateService, SyncService } from '../../../core/services';
import { CardService } from './card.service';

describe('CardService', () => {
  let service: CardService;
  let sync: ReturnType<typeof createMockSyncService>;
  let db: ReturnType<typeof createMockDbService>;
  let http: ReturnType<typeof createMockHttpService>;
  let localState: ReturnType<typeof createMockLocalStateService>;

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

  it('refreshes cards and blocks from local state', async () => {
    localState.refreshCards.mockReturnValue(of(void 0));

    await firstValueFrom(service.refresh());

    expect(localState.refreshCards).toHaveBeenCalledOnce();
  });

  it('gets card name from local state', () => {
    localState.getCardName.mockReturnValue(mockCard.name);

    const result = service.getName(mockCard.id);

    expect(localState.getCardName).toHaveBeenCalledWith(mockCard.id);

    expect(result).toEqual(mockCard.name);
  });

  it('gets card deleted status from local state', () => {
    localState.cardDeleted.mockReturnValue(false);

    const result = service.cardDeleted(mockCard.id);

    expect(localState.cardDeleted).toHaveBeenCalledWith(mockCard.id);

    expect(result).toEqual(false);
  });

  // it('pulls data from backend and updates front end', async () => {
  //   http.post.mockReturnValue(of(mockCardSyncs));

  //   db.bulkPut.mockReturnValue(of(undefined));

  //   deckCardService.refresh.mockReturnValue(of(undefined));

  //   db.getAll.mockImplementation((table: string) => {
  //     if (table === 'cards') return of([mockCard]);
  //     if (table === 'blocks') return of(mockBlocks);
  //     return of([]);
  //   });

  //   await firstValueFrom(service.pull(mockPullCardsRequest));

  //   expect(service.getCard(mockCardDto.id)).toEqual(mockCard);
  //   expect(service.getBlocks(mockCardDto.id)).toEqual(mockBlocks);
  // });

  // it('applies backend card sync and sets current sequence', async () => {
  //   db.put.mockReturnValue(of(undefined));
  //   db.bulkPut.mockReturnValue(of(undefined));
  //   db.bulkDelete.mockReturnValue(of(undefined));

  //   deckCardService.getDeckCardsByCard.mockReturnValue([]);
  //   deckCardService.refresh.mockReturnValue(of(undefined));

  //   db.getAll.mockImplementation((table: string) => {
  //     if (table === 'cards') return of([mockCard]);
  //     if (table === 'blocks') return of(mockBlocks);
  //     return of([]);
  //   });

  //   sync.setCurrentSequence.mockReturnValue(of(undefined));

  //   await firstValueFrom(service.refreshFromSync(mockCardSync));

  //   expect(db.put).toHaveBeenCalledWith('cards', mockCard);
  //   expect(db.bulkPut).toHaveBeenCalledWith('blocks', mockBlocks);
  //   expect(sync.setCurrentSequence).toHaveBeenCalledWith(12);

  //   expect(service.getCard(mockCard.id)).toEqual(mockCard);
  // });

  // it('does not refresh deck cards when sync has no deck cards', async () => {
  //   const syncWithoutDeckCards = {
  //     ...mockCardSync,
  //     deckCards: [],
  //   };

  //   db.put.mockReturnValue(of(undefined));
  //   db.bulkPut.mockReturnValue(of(undefined));
  //   db.getAll.mockImplementation((table: string) => {
  //     if (table === 'cards') return of([mockCard]);
  //     if (table === 'blocks') return of(mockBlocks);
  //     return of([]);
  //   });
  //   sync.setCurrentSequence.mockReturnValue(of(undefined));

  //   await firstValueFrom(service.refreshFromSync(syncWithoutDeckCards));

  //   expect(deckCardService.refresh).not.toHaveBeenCalled();
  // });

  it('adds a card, blocks, deck cards, refreshes, and queues sync service', async () => {
    db.add.mockReturnValue(of(undefined));
    db.bulkAdd.mockReturnValue(of(undefined));

    localState.refreshDeckCards.mockReturnValue(of(undefined));

    db.getAll.mockImplementation((table: string) => {
      if (table === 'cards') return of([mockCard]);
      if (table === 'blocks') return of(mockBlocks);
      return of([]);
    });
    sync.addToQueue.mockReturnValue(of(undefined));

    localState.getCard.mockReturnValue(mockCard);
    localState.getBlocks.mockReturnValue(mockBlocks);

    await firstValueFrom(service.add(mockCardRequest));

    expect(db.add).toHaveBeenCalledWith('cards', mockCardRequest.card);
    expect(db.bulkAdd).toHaveBeenCalledWith('blocks', mockCardRequest.blocks);
    expect(db.bulkAdd).toHaveBeenCalledWith('deckCards', mockCardRequest.deckCards);

    expect(sync.addToQueue).toHaveBeenCalledWith(
      expect.objectContaining({
        method: 'POST',
        path: 'card/create',
        payload: mockCardRequest,
        status: 'Pending',
      }),
    );

    expect(service.getCard(mockCard.id)).toEqual(mockCard);
    expect(service.getBlocks(mockCard.id)).toEqual(mockBlocks);
  });

  it('queues sync even when adding a card without deck cards', async () => {
    db.add.mockReturnValue(of(undefined));
    db.bulkAdd.mockReturnValue(of(undefined));
    db.getAll.mockImplementation((table: string) => {
      if (table === 'cards') return of([mockCard]);
      if (table === 'blocks') return of(mockBlocks);
      return of([]);
    });
    sync.addToQueue.mockReturnValue(of(undefined));

    await firstValueFrom(service.add(mockCardRequestEmptyDeckCards));

    expect(db.bulkAdd).not.toHaveBeenCalledWith('deckCards', []);
    expect(localState.refreshDeckCards).not.toHaveBeenCalled();

    expect(sync.addToQueue).toHaveBeenCalledWith(
      expect.objectContaining({
        method: 'POST',
        path: 'card/create',
        payload: mockCardRequestEmptyDeckCards,
      }),
    );
  });

  it('puts card changes and queues edit sync', async () => {
    db.put.mockReturnValue(of(undefined));
    db.bulkPut.mockReturnValue(of(undefined));

    localState.getDeckCardsByCard.mockReturnValue([mockDeckCard1]);
    localState.refreshDeckCards.mockReturnValue(of(undefined));

    db.bulkDelete.mockReturnValue(of(undefined));
    db.bulkPut.mockReturnValue(of(undefined));

    sync.addToQueue.mockReturnValue(of(undefined));

    db.getAll.mockImplementation((table: string) => {
      if (table === 'cards') return of([mockCard]);
      if (table === 'blocks') return of(mockBlocks);
      return of([]);
    });

    localState.getCard.mockReturnValue(mockCard);
    localState.getBlocks.mockReturnValue(mockBlocks);

    const tx = {
      put: vi.fn().mockResolvedValue(undefined),
      bulkPut: vi.fn().mockResolvedValue(undefined),
      bulkDelete: vi.fn().mockResolvedValue(undefined),
    };

    db.transaction.mockImplementation((_stores, action) => from(action(tx)));

    await firstValueFrom(service.edit(mockCardRequest));

    expect(db.put).toHaveBeenCalledWith('cards', mockCardRequest.card);
    expect(db.bulkPut).toHaveBeenCalledWith('blocks', mockCardRequest.blocks);

    expect(sync.addToQueue).toHaveBeenCalledWith(
      expect.objectContaining({
        method: 'PATCH',
        path: 'card/edit',
        payload: mockCardRequest,
        status: 'Pending',
      }),
    );

    expect(service.getCard(mockCard.id)).toEqual(mockCard);
    expect(service.getBlocks(mockCard.id)).toEqual(mockBlocks);
  });

  it('queues edit sync when there are no deck cards', async () => {
    db.put.mockReturnValue(of(undefined));
    db.bulkPut.mockReturnValue(of(undefined));
    db.getAll.mockImplementation((table: string) => {
      if (table === 'cards') return of([mockCard]);
      if (table === 'blocks') return of(mockBlocks);
      return of([]);
    });
    sync.addToQueue.mockReturnValue(of(undefined));

    await firstValueFrom(service.edit(mockCardRequestEmptyDeckCards));

    expect(db.bulkDelete).not.toHaveBeenCalled();
    expect(localState.refreshDeckCards).not.toHaveBeenCalled();

    expect(sync.addToQueue).toHaveBeenCalledWith(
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

    db.bulkPut.mockReturnValue(of(undefined));
    db.getAll.mockImplementation((table: string) => {
      if (table === 'cards') return of([]);
      if (table === 'blocks') return of(mockBlocks);
      return of([]);
    });
    sync.addToQueue.mockReturnValue(of(undefined));

    await firstValueFrom(service.delete([deletedCard]));

    expect(db.bulkPut).toHaveBeenCalledWith(
      'cards',
      expect.arrayContaining([
        expect.objectContaining({
          id: deletedCard.id,
          deletedAt: expect.any(Date),
        }),
      ]),
    );

    expect(sync.addToQueue).toHaveBeenCalledWith(
      expect.objectContaining({
        method: 'PATCH',
        path: 'card/delete',
        payload: { ids: [deletedCard.id] },
        status: 'Pending',
      }),
    );
  });
});
