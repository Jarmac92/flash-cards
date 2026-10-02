import { TestBed } from '@angular/core/testing';
import { of, firstValueFrom, from } from 'rxjs';
import { mockDeck, mockDeckCards, mockDeckChildren, mockDeckRequest } from '../../../../test/data';
import { createDeck } from '../../../../test/factories';
import {
  createMockSyncService,
  createMockDbService,
  createMockHttpService,
  createMockLocalStateService,
} from '../../../../test/mocks';
import { DbService, HttpService, LocalStateService, SyncService } from '../../../core/services';
import { DeckService } from './deck.service';
import { DeleteItem } from '../../../core/models';

describe('DeckService', () => {
  let service: DeckService;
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
        DeckService,
        { provide: DbService, useValue: db },
        { provide: HttpService, useValue: http },
        { provide: SyncService, useValue: sync },
        { provide: LocalStateService, useValue: localState },
      ],
    });
    service = TestBed.inject(DeckService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('refreshes decks from local state', async () => {
    localState.refreshDecks.mockReturnValue(of(void 0));

    await firstValueFrom(service.refresh());

    expect(localState.refreshDecks).toHaveBeenCalledOnce();
  });

  it('gets deck deleted status from local state', () => {
    localState.deckDeleted.mockReturnValue(false);

    const result = service.deckDeleted(mockDeck.id);

    expect(localState.deckDeleted).toHaveBeenCalledWith(mockDeck.id);

    expect(result).toEqual(false);
  });

  it('adds a deck request, refreshes, and queues sync service', async () => {
    db.add.mockReturnValue(of(undefined));
    db.bulkAdd.mockReturnValue(of(undefined));

    localState.refreshDeckCards.mockReturnValue(of(undefined));
    localState.refreshDeckChildren.mockReturnValue(of(undefined));

    db.getAll.mockImplementation((table: string) => {
      if (table === 'deck') return of([mockDeck]);
      return of([]);
    });

    sync.addToQueue.mockReturnValue(of(undefined));

    localState.getDeck.mockReturnValue(mockDeck);

    await firstValueFrom(service.add(mockDeckRequest));

    expect(db.add).toHaveBeenCalledWith('deck', mockDeck);
    expect(db.bulkAdd).toHaveBeenCalledWith('deckCards', mockDeckRequest.deckCards);
    expect(db.bulkAdd).toHaveBeenCalledWith('deckChildren', mockDeckRequest.deckChildren);

    expect(sync.addToQueue).toHaveBeenCalledWith(
      expect.objectContaining({
        method: 'POST',
        path: 'deck/create',
        payload: mockDeckRequest,
        queueStatus: 'Pending',
      }),
    );

    expect(service.getDeck(mockDeck.id)).toEqual(mockDeck);
  });

  it('puts deck request changes and queues edit sync', async () => {
    db.put.mockReturnValue(of(undefined));
    db.bulkPut.mockReturnValue(of(undefined));
    db.bulkDelete.mockReturnValue(of(undefined));

    localState.getDeckCardsByDeck.mockReturnValue(mockDeckCards);
    localState.getDeckChildrenByParent.mockReturnValue(mockDeckChildren);

    localState.refreshDeckCards.mockReturnValue(of(undefined));
    localState.refreshDeckChildren.mockReturnValue(of(undefined));

    sync.addToQueue.mockReturnValue(of(undefined));

    db.getAll.mockImplementation((table: string) => {
      if (table === 'deck') return of([mockDeck]);
      return of([]);
    });

    localState.getDeck.mockReturnValue(mockDeck);

    const tx = {
      put: vi.fn().mockResolvedValue(undefined),
      bulkPut: vi.fn().mockResolvedValue(undefined),
      bulkDelete: vi.fn().mockResolvedValue(undefined),
    };

    db.transaction.mockImplementation((_stores, action) => from(action(tx)));

    await firstValueFrom(service.edit(mockDeckRequest));

    expect(db.put).toHaveBeenCalledWith('deck', mockDeck);
    expect(tx.bulkDelete).toHaveBeenCalledWith(
      'deckCards',
      mockDeckCards.map((dc) => [dc.deckId, dc.cardId]),
    );

    expect(tx.bulkPut).toHaveBeenCalledWith('deckCards', mockDeckRequest.deckCards);

    expect(tx.bulkDelete).toHaveBeenCalledWith(
      'deckChildren',
      mockDeckChildren.map((dc) => [dc.parentDeckId, dc.childDeckId]),
    );

    expect(tx.bulkPut).toHaveBeenCalledWith('deckChildren', mockDeckRequest.deckChildren);

    expect(sync.addToQueue).toHaveBeenCalledWith(
      expect.objectContaining({
        method: 'PATCH',
        path: 'deck/edit',
        payload: mockDeckRequest,
        queueStatus: 'Pending',
      }),
    );

    expect(service.getDeck(mockDeck.id)).toEqual(mockDeck);
  });

  it('soft deletes deck locally and queues delete sync', async () => {
    const deletedDeck = createDeck({
      deletedAt: undefined,
    });

    db.bulkPut.mockReturnValue(of(undefined));
    db.getAll.mockImplementation((table: string) => {
      if (table === 'deck') return of([]);
      return of([]);
    });
    sync.addToQueue.mockReturnValue(of(undefined));

    await firstValueFrom(service.delete([deletedDeck]));

    expect(db.bulkPut).toHaveBeenCalledWith(
      'deck',
      expect.arrayContaining([
        expect.objectContaining({
          id: deletedDeck.id,
          deletedAt: expect.any(Date),
        }),
      ]),
    );

    expect(sync.addToQueue).toHaveBeenCalledWith(
      expect.objectContaining({
        method: 'PATCH',
        path: 'deck/delete',
        payload: { items: [new DeleteItem(deletedDeck.id, deletedDeck.version)] },
        queueStatus: 'Pending',
      }),
    );
  });
});
