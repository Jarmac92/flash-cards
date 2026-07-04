import { TestBed } from '@angular/core/testing';
import { of, firstValueFrom } from 'rxjs';
import { mockDeck, mockDeckSyncs, mockDeckSync } from '../../../../test/data';
import { mockPullDecksRequest } from '../../../../test/data/pull-decks-request';
import { createDeck } from '../../../../test/factories';
import {
  createMockSyncService,
  createMockDbService,
  createMockHttpService,
  createMockDeckCardService,
} from '../../../../test/mocks';
import { DbService, HttpService, SyncService } from '../../../core/services';
import { DeckService } from './deck.service';
import { DeckCardService } from '../../deck-cards/services/deck-card.service';

describe('DeckService', () => {
  let service: DeckService;
  let sync: ReturnType<typeof createMockSyncService>;
  let db: ReturnType<typeof createMockDbService>;
  let http: ReturnType<typeof createMockHttpService>;
  let deckCardService: ReturnType<typeof createMockDeckCardService>;

  beforeEach(() => {
    db = createMockDbService();
    sync = createMockSyncService();
    http = createMockHttpService();
    deckCardService = createMockDeckCardService();

    TestBed.configureTestingModule({
      providers: [
        DeckService,
        { provide: DbService, useValue: db },
        { provide: HttpService, useValue: http },
        { provide: SyncService, useValue: sync },
        { provide: DeckCardService, useValue: deckCardService },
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

    db.getAll.mockImplementation((table: string) => {
      if (table === 'deck') return of([mockDeck]);
      return of([]);
    });

    await firstValueFrom(service.pull(mockPullDecksRequest.ids));

    expect(service.getDeck(mockDeck.id)).toEqual(mockDeck);
  });

  it('applies backend deck sync and sets current sequence', async () => {
    db.put.mockReturnValue(of(undefined));
    db.bulkPut.mockReturnValue(of(undefined));
    db.bulkDelete.mockReturnValue(of(undefined));

    deckCardService.getDeckCardsByDeck.mockReturnValue([]);
    deckCardService.refresh.mockReturnValue(of(undefined));

    db.getAll.mockImplementation((table: string) => {
      if (table === 'deck') return of([mockDeck]);
      return of([]);
    });

    sync.setCurrentSequence.mockReturnValue(of(undefined));

    await firstValueFrom(service.refreshFromSync(mockDeckSync));

    expect(db.put).toHaveBeenCalledWith('deck', mockDeck);
    expect(sync.setCurrentSequence).toHaveBeenCalledWith(9);

    expect(service.getDeck(mockDeck.id)).toEqual(mockDeck);
  });

  it('does not refresh deck cards when sync has no deck cards', async () => {
    const syncWithoutDeckCards = {
      ...mockDeckSync,
      deckCards: [],
    };

    db.put.mockReturnValue(of(undefined));
    db.bulkPut.mockReturnValue(of(undefined));
    db.getAll.mockImplementation((table: string) => {
      if (table === 'decks') return of([mockDeck]);
      return of([]);
    });
    sync.setCurrentSequence.mockReturnValue(of(undefined));

    await firstValueFrom(service.refreshFromSync(syncWithoutDeckCards));

    expect(deckCardService.refresh).not.toHaveBeenCalled();
  });

  it('adds a deck, deck cards, refreshes, and queues sync service', async () => {
    db.add.mockReturnValue(of(undefined));
    db.getAll.mockImplementation((table: string) => {
      if (table === 'deck') return of([mockDeck]);
      return of([]);
    });
    sync.addToQueue.mockReturnValue(of(undefined));

    await firstValueFrom(service.add(mockDeck));

    expect(db.add).toHaveBeenCalledWith('deck', mockDeck);

    expect(sync.addToQueue).toHaveBeenCalledWith(
      expect.objectContaining({
        method: 'POST',
        path: 'deck/create',
        payload: { Deck: mockDeck },
        status: 'Pending',
      }),
    );

    expect(service.getDeck(mockDeck.id)).toEqual(mockDeck);
  });

  it('puts card changes and queues edit sync', async () => {
    db.put.mockReturnValue(of(undefined));

    sync.addToQueue.mockReturnValue(of(undefined));

    db.getAll.mockImplementation((table: string) => {
      if (table === 'deck') return of([mockDeck]);
      return of([]);
    });

    await firstValueFrom(service.edit(mockDeck));

    expect(db.put).toHaveBeenCalledWith('deck', mockDeck);

    expect(sync.addToQueue).toHaveBeenCalledWith(
      expect.objectContaining({
        method: 'PATCH',
        path: 'deck/edit',
        payload: { Deck: mockDeck },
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
