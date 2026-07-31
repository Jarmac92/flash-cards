import { BehaviorSubject, Observable, of } from "rxjs";
import { DeckChild } from "../../app/features/deck-children/models";

type MockDeckChildService = {
  deckChildrenSubject: BehaviorSubject<DeckChild[]>;
  deckChildren$: Observable<DeckChild[]>;
  refresh: ReturnType<typeof vi.fn>;
  getDeckChildrenByParent: ReturnType<typeof vi.fn>;
};

export function createMockDeckChildService(
  initialDeckChildren: DeckChild[] = [],
  overrides: Partial<MockDeckChildService> = {},
): MockDeckChildService {
  const deckChildrenSubject = new BehaviorSubject<DeckChild[]>(initialDeckChildren);

  return {
    deckChildrenSubject,
    deckChildren$: deckChildrenSubject.asObservable(),
    
    refresh: vi.fn(() => of(undefined)),
    getDeckChildrenByParent: vi.fn().mockReturnValue([]),

    ...overrides,
  };
}