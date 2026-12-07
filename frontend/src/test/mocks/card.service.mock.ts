import { BehaviorSubject, combineLatest, Observable, of } from 'rxjs';
import { FlashCard, CardBlock } from '../../app/features/cards/models';

type MockCardService = {
  cardsSubject: BehaviorSubject<FlashCard[]>;
  blocksSubject: BehaviorSubject<CardBlock[]>;

  cardStates$: Observable<[FlashCard[], CardBlock[]]>;

  refresh: ReturnType<typeof vi.fn>;
  getCard: ReturnType<typeof vi.fn>;
  getBlocks: ReturnType<typeof vi.fn>;
  add: ReturnType<typeof vi.fn>;
  edit: ReturnType<typeof vi.fn>;
  delete: ReturnType<typeof vi.fn>;
  cardDeleted: ReturnType<typeof vi.fn>;
  getName: ReturnType<typeof vi.fn>;
  decksAssignedToCard: ReturnType<typeof vi.fn>;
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

    cardStates$: combineLatest([
      cardsSubject.asObservable(),
      blocksSubject.asObservable(),
    ]),

    refresh: vi.fn(() => of(void 0)),
    getCard: vi.fn(),
    getBlocks: vi.fn((cardId: string) =>
      blocksSubject.value.filter((block) => block.cardId === cardId),
    ),
    add: vi.fn(() => of(void 0)),
    edit: vi.fn(() => of(void 0)),
    delete: vi.fn(() => of(void 0)),
    cardDeleted: vi.fn(),
    getName: vi.fn(),
    decksAssignedToCard: vi.fn().mockReturnValue([]),

    ...overrides,
  };
}