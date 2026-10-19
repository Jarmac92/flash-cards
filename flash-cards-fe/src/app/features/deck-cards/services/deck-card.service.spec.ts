import { TestBed } from '@angular/core/testing';
import { createMockDbService, createMockLocalStateService } from '../../../../test/mocks';
import { DbService, LocalStateService } from '../../../core/services';
import { DeckCardService } from './deck-card.service';
import { createDeckCard } from '../../../../test/factories';

describe('DeckCardService', () => {
  let service: DeckCardService;
  let db: ReturnType<typeof createMockDbService>;
  let localState: ReturnType<typeof createMockLocalStateService>;

  const mockDeckCard = createDeckCard();

  beforeEach(() => {
    db = createMockDbService();
    localState = createMockLocalStateService();

    TestBed.configureTestingModule({
      providers: [
        DeckCardService, 
        { provide: DbService, useValue: db },
        { provide: LocalStateService, useValue: localState}
      ],
    });
    service = TestBed.inject(DeckCardService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('gets deck cards by card from local state', () => {
    localState.getDeckCardsByCard.mockReturnValue([mockDeckCard]);

    const result = service.getDeckCardsByCard(mockDeckCard.cardId);

    expect(localState.getDeckCardsByCard).toHaveBeenCalledWith(mockDeckCard.cardId);

    expect(result).toEqual([mockDeckCard]);
  });

  it('gets deck cards by deck from local state', () => {
    localState.getDeckCardsByDeck.mockReturnValue([mockDeckCard]);

    const result = service.getDeckCardsByDeck(mockDeckCard.deckId);

    expect(localState.getDeckCardsByDeck).toHaveBeenCalledWith(mockDeckCard.deckId);

    expect(result).toEqual([mockDeckCard]);
  });

  it('returns the last position from local state', () => {
    localState.getLastPosition.mockReturnValue(5);

    const result = service.getLastPosition(mockDeckCard.deckId);

    expect(localState.getLastPosition).toHaveBeenCalledWith(mockDeckCard.deckId);
    expect(result).toBe(5);
  });
});
