import { TestBed } from '@angular/core/testing';
import { of, firstValueFrom } from 'rxjs';
import { mockDeckCard1 } from '../../../../test/data';
import { createMockSyncService, createMockDbService } from '../../../../test/mocks';
import { DbService, SyncService } from '../../../core/services';
import { DeckCardService } from './deck-card.service';
import { createDeckCard } from '../../../../test/factories';

describe('DeckCardService', () => {
  let service: DeckCardService;
  let sync: ReturnType<typeof createMockSyncService>;
  let db: ReturnType<typeof createMockDbService>;

  beforeEach(() => {
    db = createMockDbService();
    sync = createMockSyncService();

    TestBed.configureTestingModule({
      providers: [
        DeckCardService,
        { provide: DbService, useValue: db },
        { provide: SyncService, useValue: sync },
      ],
    });
    service = TestBed.inject(DeckCardService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('refreshes deck cards from indexed db', async () => {
    db.getAll.mockImplementation((table: string) => {
      if (table === 'deckCards') return of([mockDeckCard1]);
      return of([]);
    });

    await firstValueFrom(service.refresh());

    expect(service.getDeckCardsByCard(mockDeckCard1.cardId)).toEqual([mockDeckCard1]);
    expect(service.getDeckCardsByDeck(mockDeckCard1.deckId)).toEqual([mockDeckCard1]);
  });

  it('adds deck cards, refreshes, and queues sync service', async () => {
    db.bulkAdd.mockReturnValue(of(undefined));
    db.getAll.mockImplementation((table: string) => {
      if (table === 'deckCards') return of([mockDeckCard1]);
      return of([]);
    });
    sync.addToQueue.mockReturnValue(of(undefined));

    await firstValueFrom(service.addDeckCards(mockDeckCard1.deckId, [mockDeckCard1]));

    expect(db.bulkAdd).toHaveBeenCalledWith('deckCards', [mockDeckCard1]);

    expect(sync.addToQueue).toHaveBeenCalledWith(
      expect.objectContaining({
        method: 'POST',
        path: `deck/${mockDeckCard1.deckId}/cards`,
        payload: {
          DeckCards: [mockDeckCard1],
        },
        status: 'Pending',
      }),
    );

    expect(service.getDeckCardsByCard(mockDeckCard1.cardId)).toEqual([mockDeckCard1]);
    expect(service.getDeckCardsByDeck(mockDeckCard1.deckId)).toEqual([mockDeckCard1]);
  });

  it('puts deck cards and queues edit sync', async () => {
    db.bulkPut.mockReturnValue(of(undefined));

    sync.addToQueue.mockReturnValue(of(undefined));

    db.getAll.mockImplementation((table: string) => {
      if (table === 'deckCards') return of([mockDeckCard1]);
      return of([]);
    });

    await firstValueFrom(service.editDeckCards(mockDeckCard1.deckId, [mockDeckCard1]));

    expect(db.bulkPut).toHaveBeenCalledWith('deckCards', [mockDeckCard1]);

    expect(sync.addToQueue).toHaveBeenCalledWith(
      expect.objectContaining({
        method: 'PATCH',
        path: `deck/${mockDeckCard1.deckId}/cards`,
        payload: {
          DeckCards: [mockDeckCard1],
        },
        status: 'Pending',
      }),
    );

    expect(service.getDeckCardsByCard(mockDeckCard1.cardId)).toEqual([mockDeckCard1]);
    expect(service.getDeckCardsByDeck(mockDeckCard1.deckId)).toEqual([mockDeckCard1]);
  });

  it('deletes deck cards locally and queues delete sync', async () => {
    db.bulkDelete.mockReturnValue(of(undefined));
    db.getAll.mockImplementation((table: string) => {
      if (table === 'deckCards') return of([]);
      return of([]);
    });
    sync.addToQueue.mockReturnValue(of(undefined));

    await firstValueFrom(service.deleteDeckCards(mockDeckCard1.deckId, [mockDeckCard1.cardId]));

    expect(db.bulkDelete).toHaveBeenCalledWith('deckCards', [
      [mockDeckCard1.deckId, mockDeckCard1.cardId],
    ]);

    expect(sync.addToQueue).toHaveBeenCalledWith(
      expect.objectContaining({
        method: 'DELETE',
        path: `deck/${mockDeckCard1.deckId}/cards`,
        payload: {
          CardIds: [mockDeckCard1.cardId],
        },
        status: 'Pending',
      }),
    );

    expect(service.getDeckCardsByCard(mockDeckCard1.cardId)).toEqual([]);
    expect(service.getDeckCardsByDeck(mockDeckCard1.deckId)).toEqual([]);
  });

  describe('getLastPosition', () => {
    it('returns -1 when the deck has no cards', () => {
      vi.spyOn(service, 'getDeckCardsByDeck').mockReturnValue([]);

      expect(service.getLastPosition('deck-1')).toBe(-1);
    });

    it('returns the highest position for the deck', () => {
      vi.spyOn(service, 'getDeckCardsByDeck').mockReturnValue([
        createDeckCard({ deckId: 'deck-1', cardId: 'card-1', position: 0 }),
        createDeckCard({ deckId: 'deck-1', cardId: 'card-2', position: 3 }),
        createDeckCard({ deckId: 'deck-1', cardId: 'card-3', position: 1 }),
      ]);

      expect(service.getLastPosition('deck-1')).toBe(3);
    });
  });
});
