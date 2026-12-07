import { TestBed } from '@angular/core/testing';
import { of, firstValueFrom } from 'rxjs';
import { createDeck, createDeckCard, createDeckChild, createDeckRequest } from '../../../../test/factories';
import {
  createMockSyncService,
  createMockDbService,
  createMockHttpService,
  createMockLocalStateService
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

  const mockDeck = createDeck();
  const mockDeckCards = [createDeckCard()];
  const mockDeckChildren = [createDeckChild()];
  const mockDeckRequest = createDeckRequest({deck: mockDeck, deckCards: mockDeckCards, deckChildren: mockDeckChildren});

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

  it('gets deck deleted status from local state', () => {
    localState.deckDeleted.mockReturnValue(false);

    const result = service.deckDeleted(mockDeck.id);

    expect(localState.deckDeleted).toHaveBeenCalledWith(mockDeck.id);

    expect(result).toEqual(false);
  });

  it('adds a deck request and queues sync service', async () => {
    localState.getDeck.mockReturnValue(mockDeck);

    await firstValueFrom(service.add(mockDeckRequest));

    expect(db.tx.add).toHaveBeenCalledWith('decks', mockDeck);
    expect(db.tx.bulkAdd).toHaveBeenCalledWith('deckCards', mockDeckRequest.deckCards);
    expect(db.tx.bulkAdd).toHaveBeenCalledWith('deckChildren', mockDeckRequest.deckChildren);

    expect(db.tx.add).toHaveBeenCalledWith(
      "queue",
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
    localState.getDeckCardsByDeck.mockReturnValue(mockDeckCards);
    localState.getDeckChildrenByParent.mockReturnValue(mockDeckChildren);

    db.getAll.mockImplementation((table: string) => {
      if (table === 'decks') return of([mockDeck]);
      return of([]);
    });

    localState.getDeck.mockReturnValue(mockDeck);

    await firstValueFrom(service.edit(mockDeckRequest));

    expect(db.tx.put).toHaveBeenCalledWith('decks', mockDeck);

    expect(db.tx.add).toHaveBeenCalledWith(
      "queue",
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

    db.getAll.mockImplementation((table: string) => {
      if (table === 'decks') return of([]);
      return of([]);
    });

    await firstValueFrom(service.delete([deletedDeck]));

    expect(db.tx.bulkPut).toHaveBeenCalledWith(
      'decks',
      expect.arrayContaining([
        expect.objectContaining({
          id: deletedDeck.id,
          deletedAt: expect.any(Date),
        }),
      ]),
    );

    expect(db.tx.add).toHaveBeenCalledWith(
      'queue',
      expect.objectContaining({
        method: 'PATCH',
        path: 'deck/delete',
        payload: { items: [new DeleteItem(deletedDeck.id, deletedDeck.version)] },
        queueStatus: 'Pending',
      }),
    );
  });
});
