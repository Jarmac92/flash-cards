import { BehaviorSubject, map, Observable, of } from "rxjs";
import { OfflineRequest } from "../../app/core/models";
import { Signal } from "@angular/core";
import { toSignal } from "@angular/core/rxjs-interop";

type MockSyncService = {
  queue$: Observable<OfflineRequest[]>;
  readonly queueCount: Signal<number>;
  syncingSubject: BehaviorSubject<boolean>;
  isSyncing$: Observable<boolean>;
  requestSync: ReturnType<typeof vi.fn>;
  syncLock: ReturnType<typeof vi.fn>;
  runSync: ReturnType<typeof vi.fn>;
  getChanges: ReturnType<typeof vi.fn>;
  handleSyncUpdate: ReturnType<typeof vi.fn>;
  manualFullSync: ReturnType<typeof vi.fn>;
  getQueue: ReturnType<typeof vi.fn>;
  addToQueue: ReturnType<typeof vi.fn>;
  updateQueue: ReturnType<typeof vi.fn>;
  deleteFromQueue: ReturnType<typeof vi.fn>;
  syncQueue: ReturnType<typeof vi.fn>;
  handleRequest: ReturnType<typeof vi.fn>;
};

export function createMockSyncService(
  initalQueue: OfflineRequest[] = [],
  initialSyncingStatus: boolean = false,
  overrides: Partial<MockSyncService> = {},
): MockSyncService {
  const queueSubject = new BehaviorSubject<OfflineRequest[]>(initalQueue);
  const syncingSubject = new BehaviorSubject<boolean>(initialSyncingStatus);

  return {
    queue$: queueSubject.asObservable(),
    syncingSubject,
    queueCount: toSignal(
    queueSubject.pipe(map((items) => items.length)),
    {
      requireSync: true,
      manualCleanup: true,
    },
  ),
    isSyncing$: syncingSubject.asObservable(),
    requestSync: vi.fn(),
    syncLock: vi.fn(() => of(void 0)),
    runSync: vi.fn(() => of(void 0)),
    getChanges: vi.fn(() => of(void 0)),
    handleSyncUpdate: vi.fn(() => of(void 0)),
    manualFullSync: vi.fn(() => of(void 0)),
    getQueue: vi.fn(() => of(initalQueue)),
    addToQueue: vi.fn(() => of(void 0)),
    updateQueue: vi.fn(() => of(void 0)),
    deleteFromQueue: vi.fn(() => of(void 0)),
    syncQueue: vi.fn(() => of(void 0)),
    handleRequest: vi.fn(() => of(void 0)),

    ...overrides,
  };
}
