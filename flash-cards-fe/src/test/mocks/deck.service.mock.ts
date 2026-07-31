import { BehaviorSubject, Observable, of } from 'rxjs';
import { Deck } from '../../app/features/decks/models';

type MockDeckService = {
  decksSubject: BehaviorSubject<Deck[]>;
  decks$: Observable<Deck[]>;
  refresh: ReturnType<typeof vi.fn>;
  getDeck: ReturnType<typeof vi.fn>;
  deckDeleted: ReturnType<typeof vi.fn>;
  pull: ReturnType<typeof vi.fn>;
  refreshFromSync: ReturnType<typeof vi.fn>;
  add: ReturnType<typeof vi.fn>;
  edit: ReturnType<typeof vi.fn>;
  delete: ReturnType<typeof vi.fn>;
};

export function createMockDeckService(
  initialDecks: Deck[] = [],
  overrides: Partial<MockDeckService> = {},
): MockDeckService {
  const decksSubject = new BehaviorSubject<Deck[]>(initialDecks);

  return {
    decksSubject,
    decks$: decksSubject.asObservable(),
    refresh: vi.fn(() => of(undefined)),
    getDeck: vi.fn(),
    deckDeleted: vi.fn().mockReturnValue(false),
    pull: vi.fn(() => of(undefined)),
    refreshFromSync: vi.fn(() => of(undefined)),
    add: vi.fn(() => of(undefined)),
    edit: vi.fn(() => of(undefined)),
    delete: vi.fn(() => of(undefined)),

    ...overrides,
  };
}