import { BehaviorSubject, Observable, of } from "rxjs";
import { CardProgress } from "../../app/features/card-progress/models";

type MockCardProgressService = {
  progressSubject: BehaviorSubject<CardProgress[]>;
  progress$: Observable<CardProgress[]>;
  refresh: ReturnType<typeof vi.fn>;
  getStudyKey: ReturnType<typeof vi.fn>;
  getDeckProgress: ReturnType<typeof vi.fn>;
  pull: ReturnType<typeof vi.fn>;
  refreshFromSync: ReturnType<typeof vi.fn>;
  review: ReturnType<typeof vi.fn>;
  reset: ReturnType<typeof vi.fn>;
};

export function createMockCardProgressService(
  initialProgress: CardProgress[] = [],
  overrides: Partial<MockCardProgressService> = {},
): MockCardProgressService {
  const progressSubject = new BehaviorSubject<CardProgress[]>(initialProgress);

  return {
    progressSubject,
    progress$: progressSubject.asObservable(),
    refresh: vi.fn(() => of(undefined)),
    getStudyKey: vi.fn(),
    getDeckProgress: vi.fn(),
    pull: vi.fn(() => of(undefined)),
    refreshFromSync: vi.fn(() => of(undefined)),
    review: vi.fn(() => of(undefined)),
    reset: vi.fn(() => of(undefined)),

    ...overrides,
  };
}