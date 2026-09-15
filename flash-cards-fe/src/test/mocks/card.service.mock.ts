import { BehaviorSubject, Observable, of } from 'rxjs';
import { CardBlock, FlashCard } from '../../app/features/cards/models';

type MockCardService = {
  cardsSubject: BehaviorSubject<FlashCard[]>;
  cards$: Observable<FlashCard[]>;
  blocksSubject: BehaviorSubject<CardBlock[]>;
  blocks$: Observable<CardBlock[]>;
  refresh: ReturnType<typeof vi.fn>;
  getCard: ReturnType<typeof vi.fn>;
  getBlocks: ReturnType<typeof vi.fn>;
  add: ReturnType<typeof vi.fn>;
  edit: ReturnType<typeof vi.fn>;
  delete: ReturnType<typeof vi.fn>;
  cardDeleted: ReturnType<typeof vi.fn>;
  getName: ReturnType<typeof vi.fn>;
};

export function createMockCardService(
  initialCards: FlashCard[] = [],
  initialBlocks: CardBlock[] = [],
  overrides: Partial<MockCardService> = {},
): MockCardService {
  const cardsSubject = new BehaviorSubject<FlashCard[]>(initialCards);
  const blocksSubject = new BehaviorSubject<CardBlock[]>(initialBlocks);

  return {
    cardsSubject,
    blocksSubject,
    cards$: cardsSubject.asObservable(),
    blocks$: blocksSubject.asObservable(),
    refresh: vi.fn(() => of(undefined)),
    getCard: vi.fn(),
    getBlocks: vi.fn().mockReturnValue(initialBlocks),
    add: vi.fn(() => of(undefined)),
    edit: vi.fn(() => of(undefined)),
    delete: vi.fn(() => of(undefined)),
    cardDeleted: vi.fn(),
    getName: vi.fn(),

    ...overrides,
  };
}
