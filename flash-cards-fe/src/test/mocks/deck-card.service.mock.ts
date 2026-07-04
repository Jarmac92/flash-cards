import { BehaviorSubject, Observable, of } from "rxjs";
import { DeckCard } from "../../app/features/deck-cards/models";

type MockDeckCardService = {
  deckCardsSubject: BehaviorSubject<DeckCard[]>;
  deckCards$: Observable<DeckCard[]>;
  refresh: ReturnType<typeof vi.fn>;
  getDeckCardsByCard: ReturnType<typeof vi.fn>;
  getDeckCardsByDeck: ReturnType<typeof vi.fn>;
  getLastPosition: ReturnType<typeof vi.fn>;
  addDeckCards: ReturnType<typeof vi.fn>;
  editDeckCards: ReturnType<typeof vi.fn>;
  deleteDeckCards: ReturnType<typeof vi.fn>;
};

export function createMockDeckCardService(
  initialDeckCards: DeckCard[] = [],
  overrides: Partial<MockDeckCardService> = {},
): MockDeckCardService {
  const deckCardsSubject = new BehaviorSubject<DeckCard[]>(initialDeckCards);

  return {
    deckCardsSubject,
    deckCards$: deckCardsSubject.asObservable(),
    
    refresh: vi.fn(() => of(undefined)),
    getDeckCardsByCard: vi.fn(),
    getDeckCardsByDeck: vi.fn(),
    getLastPosition: vi.fn(),
    addDeckCards: vi.fn(() => of(undefined)),
    editDeckCards: vi.fn(() => of(undefined)),
    deleteDeckCards: vi.fn(() => of(undefined)),

    ...overrides,
  };
}
