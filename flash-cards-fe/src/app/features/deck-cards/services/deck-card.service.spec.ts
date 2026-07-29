import { TestBed } from '@angular/core/testing';
import { of, firstValueFrom } from 'rxjs';
import { mockDeckCard1 } from '../../../../test/data';
import { createMockDbService } from '../../../../test/mocks';
import { DbService } from '../../../core/services';
import { DeckCardService } from './deck-card.service';
import { createDeckCard } from '../../../../test/factories';

describe('DeckCardService', () => {
  let service: DeckCardService;
  let db: ReturnType<typeof createMockDbService>;

  beforeEach(() => {
    db = createMockDbService();

    TestBed.configureTestingModule({
      providers: [
        DeckCardService,
        { provide: DbService, useValue: db },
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
