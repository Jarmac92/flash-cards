import { BehaviorSubject, Observable, of } from 'rxjs';
import { CardProgress } from '../../app/features/card-progress/models';
import { CardBlock, FlashCard } from '../../app/features/cards/models';
import { DeckCard } from '../../app/features/deck-cards/models';
import { DeckChild } from '../../app/features/deck-children/models';
import { Deck } from '../../app/features/decks/models';

type MockLocalStateService = {
  cardsSubject: BehaviorSubject<FlashCard[]>;
  blocksSubject: BehaviorSubject<CardBlock[]>;
  decksSubject: BehaviorSubject<Deck[]>;
  progressSubject: BehaviorSubject<CardProgress[]>;
  deckCardsSubject: BehaviorSubject<DeckCard[]>;
  deckChildrenSubject: BehaviorSubject<DeckChild[]>;

  cards$: Observable<FlashCard[]>;
  blocks$: Observable<CardBlock[]>;
  decks$: Observable<Deck[]>;
  progress$: Observable<CardProgress[]>;
  deckCards$: Observable<DeckCard[]>;
  deckChildren$: Observable<DeckChild[]>;

  refresh: ReturnType<typeof vi.fn>;
  refreshCards: ReturnType<typeof vi.fn>;
  refreshDecks: ReturnType<typeof vi.fn>;
  refreshProgress: ReturnType<typeof vi.fn>;
  refreshDeckCards: ReturnType<typeof vi.fn>;
  refreshDeckChildren: ReturnType<typeof vi.fn>;

  getCard: ReturnType<typeof vi.fn>;
  getBlocks: ReturnType<typeof vi.fn>;
  cardDeleted: ReturnType<typeof vi.fn>;
  getCardName: ReturnType<typeof vi.fn>;
  getDeckCardsByCard: ReturnType<typeof vi.fn>;
  getDeckCardsByDeck: ReturnType<typeof vi.fn>;
  getLastPosition: ReturnType<typeof vi.fn>;
  getDeckChildrenByParent: ReturnType<typeof vi.fn>;
  getDeck: ReturnType<typeof vi.fn>;
  getDeckName: ReturnType<typeof vi.fn>;
  deckDeleted: ReturnType<typeof vi.fn>;
  getStudyKey: ReturnType<typeof vi.fn>;
  getDeckProgress: ReturnType<typeof vi.fn>;
  getDeckChildren: ReturnType<typeof vi.fn>;
  getCurrentSequence: ReturnType<typeof vi.fn>;
  setCurrentSequence: ReturnType<typeof vi.fn>;
};

export function createMockLocalStateService(
  initialCards: FlashCard[] = [],
  initialBlocks: CardBlock[] = [],
  initialDecks: Deck[] = [],
  initialProgress: CardProgress[] = [],
  initialDeckCards: DeckCard[] = [],
  initialDeckChildren: DeckChild[] = [],
  overrides: Partial<MockLocalStateService> = {},
): MockLocalStateService {
  const cardsSubject = new BehaviorSubject<FlashCard[]>(initialCards);
  const blocksSubject = new BehaviorSubject<CardBlock[]>(initialBlocks);
  const decksSubject = new BehaviorSubject<Deck[]>(initialDecks);
  const progressSubject = new BehaviorSubject<CardProgress[]>(initialProgress);
  const deckCardsSubject = new BehaviorSubject<DeckCard[]>(initialDeckCards);
  const deckChildrenSubject = new BehaviorSubject<DeckChild[]>(initialDeckChildren);

  return {
    cardsSubject,
    cards$: cardsSubject.asObservable(),
    blocksSubject,
    blocks$: blocksSubject.asObservable(),
    decksSubject,
    decks$: decksSubject.asObservable(),
    progressSubject,
    progress$: progressSubject.asObservable(),
    deckCardsSubject,
    deckCards$: deckCardsSubject.asObservable(),
    deckChildrenSubject,
    deckChildren$: deckChildrenSubject.asObservable(),

    refresh: vi.fn(() => of(undefined)),
    refreshCards: vi.fn(() => of(undefined)),
    refreshDecks: vi.fn(() => of(undefined)),
    refreshProgress: vi.fn(() => of(undefined)),
    refreshDeckCards: vi.fn(() => of(undefined)),
    refreshDeckChildren: vi.fn(() => of(undefined)),

    getCard: vi.fn(),
    getBlocks: vi.fn().mockReturnValue(initialBlocks),
    cardDeleted: vi.fn(),
    getCardName: vi.fn(),
    getDeckCardsByCard: vi.fn().mockReturnValue(initialDeckCards),
    getDeckCardsByDeck: vi.fn().mockReturnValue(initialDeckCards),
    getLastPosition: vi.fn(),
    getDeckChildrenByParent: vi.fn().mockReturnValue([]),
    getDeck: vi.fn(),
    getDeckName: vi.fn(),
    deckDeleted: vi.fn().mockReturnValue(false),
    getStudyKey: vi.fn(),
    getDeckProgress: vi.fn(),
    getDeckChildren: vi.fn(),
    getCurrentSequence: vi.fn(),
    setCurrentSequence: vi.fn(),
    ...overrides,
  };
}
