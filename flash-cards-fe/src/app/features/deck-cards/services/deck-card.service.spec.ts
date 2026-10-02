import { TestBed } from '@angular/core/testing';
import { createMockDbService, createMockLocalStateService } from '../../../../test/mocks';
import { DbService, LocalStateService } from '../../../core/services';
import { DeckCardService } from './deck-card.service';
import { mockDeckCard1 } from '../../../../test/data';
import { firstValueFrom, of } from 'rxjs';

describe('DeckCardService', () => {
  let service: DeckCardService;
  let db: ReturnType<typeof createMockDbService>;
  let localState: ReturnType<typeof createMockLocalStateService>;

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

  it('refreshes deck cards from local state', async () => {
    localState.refreshDeckCards.mockReturnValue(of(void 0));

    await firstValueFrom(service.refresh());

    expect(localState.refreshDeckCards).toHaveBeenCalledOnce();
  });

  it('gets deck cards by card from local state', () => {
    localState.getDeckCardsByCard.mockReturnValue([mockDeckCard1]);

    const result = service.getDeckCardsByCard(mockDeckCard1.cardId);

    expect(localState.getDeckCardsByCard).toHaveBeenCalledWith(mockDeckCard1.cardId);

    expect(result).toEqual([mockDeckCard1]);
  });

  it('gets deck cards by deck from local state', () => {
    localState.getDeckCardsByDeck.mockReturnValue([mockDeckCard1]);

    const result = service.getDeckCardsByDeck(mockDeckCard1.deckId);

    expect(localState.getDeckCardsByDeck).toHaveBeenCalledWith(mockDeckCard1.deckId);

    expect(result).toEqual([mockDeckCard1]);
  });

  it('returns the last position from local state', () => {
    localState.getLastPosition.mockReturnValue(5);

    const result = service.getLastPosition('deck-1');

    expect(localState.getLastPosition).toHaveBeenCalledWith('deck-1');
    expect(result).toBe(5);
  });
});
