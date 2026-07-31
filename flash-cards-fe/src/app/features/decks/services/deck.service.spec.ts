import { TestBed } from '@angular/core/testing';
import { of, firstValueFrom } from 'rxjs';
import { mockDeck, mockDeckSyncs, mockDeckSync, mockDeckRequest } from '../../../../test/data';
import { mockPullDecksRequest } from '../../../../test/data/pull-decks-request';
import { createDeck } from '../../../../test/factories';
import {
  createMockSyncService,
  createMockDbService,
  createMockHttpService,
  createMockDeckCardService,
  createMockDeckChildService,
} from '../../../../test/mocks';
import { DbService, HttpService, SyncService } from '../../../core/services';
import { DeckService } from './deck.service';
import { DeckCardService } from '../../deck-cards/services/deck-card.service';
import { DeckChildService } from '../../deck-children/services/deck-child.service';

describe('DeckService', () => {
  let service: DeckService;
  let sync: ReturnType<typeof createMockSyncService>;
  let db: ReturnType<typeof createMockDbService>;
  let http: ReturnType<typeof createMockHttpService>;
  let deckCardService: ReturnType<typeof createMockDeckCardService>;
  let deckChildService: ReturnType<typeof createMockDeckChildService>;

  beforeEach(() => {
    db = createMockDbService();
    sync = createMockSyncService();
    http = createMockHttpService();
    deckCardService = createMockDeckCardService();
    deckChildService = createMockDeckChildService();

    TestBed.configureTestingModule({
      providers: [
        DeckService,
        { provide: DbService, useValue: db },
        { provide: HttpService, useValue: http },
        { provide: SyncService, useValue: sync },
        { provide: DeckCardService, useValue: deckCardService },
        { provide: DeckChildService, useValue: deckChildService },
      ],
    });
    service = TestBed.inject(DeckService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('refreshes decks from indexed db', async () => {
    db.getAll.mockImplementation((table: string) => {
      if (table === 'deck') return of([mockDeck]);
      return of([]);
    });

    await firstValueFrom(service.refresh());

    expect(service.getDeck(mockDeck.id)).toEqual(mockDeck);
  });

  it('pulls data from backend and updates front end', async () => {
    http.post.mockReturnValue(of(mockDeckSyncs));
    db.bulkPut.mockReturnValue(of(undefined));

    deckCardService.refresh.mockReturnValue(of(undefined));
    deckChildService.refresh.mockReturnValue(of(undefined));

    db.getAll.mockImplementation((table: string) => {
      if (table === 'deck') return of([mockDeck]);
      return of([]);
    });

    await firstValueFrom(service.pull(mockPullDecksRequest.ids));

    expect(http.post).toHaveBeenCalledWith('deck/pull', mockPullDecksRequest.ids);

    expect(db.bulkPut).toHaveBeenCalledWith('deck', [mockDeck]);
    expect(db.bulkPut).toHaveBeenCalledWith('deckCards', mockDeckSync.deckCards);
    expect(db.bulkPut).toHaveBeenCalledWith('deckChildren', mockDeckSync.deckChildren);

    expect(deckCardService.refresh).toHaveBeenCalled();
    expect(deckChildService.refresh).toHaveBeenCalled();

    expect(service.getDeck(mockDeck.id)).toEqual(mockDeck);
  });

  it('applies backend deck sync and sets current sequence', async () => {
    db.put.mockReturnValue(of(undefined));
    db.bulkPut.mockReturnValue(of(undefined));
    db.bulkDelete.mockReturnValue(of(undefined));

    deckCardService.getDeckCardsByDeck.mockReturnValue([]);
    deckChildService.getDeckChildrenByParent.mockReturnValue([]);

    deckCardService.refresh.mockReturnValue(of(undefined));
    deckChildService.refresh.mockReturnValue(of(undefined));

    db.getAll.mockImplementation((table: string) => {
      if (table === 'deck') return of([mockDeck]);
      return of([]);
    });

    sync.setCurrentSequence.mockReturnValue(of(undefined));

    await firstValueFrom(service.refreshFromSync(mockDeckSync));

    expect(db.put).toHaveBeenCalledWith('deck', mockDeck);
    expect(db.bulkDelete).toHaveBeenCalledWith('deckCards', []);
    expect(db.bulkPut).toHaveBeenCalledWith('deckCards', mockDeckSync.deckCards);
    expect(db.bulkDelete).toHaveBeenCalledWith('deckChildren', []);
    expect(db.bulkPut).toHaveBeenCalledWith('deckChildren', mockDeckSync.deckChildren);

    expect(sync.setCurrentSequence).toHaveBeenCalledWith(9);

    expect(deckCardService.refresh).toHaveBeenCalled();
    expect(deckChildService.refresh).toHaveBeenCalled();

    expect(service.getDeck(mockDeck.id)).toEqual(mockDeck);
  });

  it('does not refresh deck cards or deck children when sync has none', async () => {
    const syncWithoutRelations = {
      ...mockDeckSync,
      deckCards: [],
      deckChildren: [],
    };

    db.put.mockReturnValue(of(undefined));

    db.getAll.mockImplementation((table: string) => {
      if (table === 'deck') return of([mockDeck]);
      return of([]);
    });

    sync.setCurrentSequence.mockReturnValue(of(undefined));

    await firstValueFrom(service.refreshFromSync(syncWithoutRelations));

    expect(deckCardService.refresh).not.toHaveBeenCalled();
    expect(deckChildService.refresh).not.toHaveBeenCalled();
  });

  it('adds a deck request, refreshes, and queues sync service', async () => {
    db.add.mockReturnValue(of(undefined));
    db.bulkAdd.mockReturnValue(of(undefined));

    deckCardService.refresh.mockReturnValue(of(undefined));
    deckChildService.refresh.mockReturnValue(of(undefined));

    db.getAll.mockImplementation((table: string) => {
      if (table === 'deck') return of([mockDeck]);
      return of([]);
    });

    sync.addToQueue.mockReturnValue(of(undefined));

    await firstValueFrom(service.add(mockDeckRequest));

    expect(db.add).toHaveBeenCalledWith('deck', mockDeck);
    expect(db.bulkAdd).toHaveBeenCalledWith('deckCards', mockDeckRequest.deckCards);
    expect(db.bulkAdd).toHaveBeenCalledWith('deckChildren', mockDeckRequest.deckChildren);

    expect(sync.addToQueue).toHaveBeenCalledWith(
      expect.objectContaining({
        method: 'POST',
        path: 'deck/create',
        payload: mockDeckRequest,
        status: 'Pending',
      }),
    );

    expect(service.getDeck(mockDeck.id)).toEqual(mockDeck);
  });

  it('puts deck request changes and queues edit sync', async () => {
    db.put.mockReturnValue(of(undefined));
    db.bulkPut.mockReturnValue(of(undefined));
    db.bulkDelete.mockReturnValue(of(undefined));

    deckCardService.getDeckCardsByDeck.mockReturnValue([]);
    deckChildService.getDeckChildrenByParent.mockReturnValue([]);

    deckCardService.refresh.mockReturnValue(of(undefined));
    deckChildService.refresh.mockReturnValue(of(undefined));

    sync.addToQueue.mockReturnValue(of(undefined));

    db.getAll.mockImplementation((table: string) => {
      if (table === 'deck') return of([mockDeck]);
      return of([]);
    });

    await firstValueFrom(service.edit(mockDeckRequest));

    expect(db.put).toHaveBeenCalledWith('deck', mockDeck);
    expect(db.bulkPut).toHaveBeenCalledWith('deckCards', mockDeckRequest.deckCards);
    expect(db.bulkPut).toHaveBeenCalledWith('deckChildren', mockDeckRequest.deckChildren);

    expect(sync.addToQueue).toHaveBeenCalledWith(
      expect.objectContaining({
        method: 'PATCH',
        path: 'deck/edit',
        payload: mockDeckRequest,
        status: 'Pending',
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
        payload: { ids: [deletedDeck.id] },
        status: 'Pending',
      }),
    );
  });

  describe('deckDeleted', () => {
    it('returns false when the deck does not exist', () => {
      expect(service.deckDeleted('missing-deck')).toBe(false);
    });

    it('returns false when the deck is not deleted', async () => {
      db.getAll.mockReturnValue(
        of([
          createDeck({
            id: 'deck-1',
            deletedAt: null,
          }),
        ]),
      );

      await firstValueFrom(service.refresh());

      expect(service.deckDeleted('deck-1')).toBe(false);
    });

    it('returns true when the deck is deleted', async () => {
      db.getAll.mockReturnValue(
        of([
          createDeck({
            id: 'deck-1',
            deletedAt: new Date(),
          }),
        ]),
      );

      await firstValueFrom(service.refresh());

      expect(service.deckDeleted('deck-1')).toBe(true);
    });
  });
});
