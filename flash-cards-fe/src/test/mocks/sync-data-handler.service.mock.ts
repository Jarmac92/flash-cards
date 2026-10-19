import { of } from "rxjs";

type MockSyncDataHandlerService = {
    fullSync: ReturnType<typeof vi.fn>;
    pullChanges: ReturnType<typeof vi.fn>;
    applyChanges: ReturnType<typeof vi.fn>;
    handleDelete: ReturnType<typeof vi.fn>;
    fetchCards: ReturnType<typeof vi.fn>;
    fetchDeck: ReturnType<typeof vi.fn>;
    fetchProgress: ReturnType<typeof vi.fn>;
    handleRefresh: ReturnType<typeof vi.fn>;
    refreshDecksFromSync: ReturnType<typeof vi.fn>;
    refreshCardsFromSync: ReturnType<typeof vi.fn>;
    refreshProgressFromSync: ReturnType<typeof vi.fn>;
    getLatestSequence: ReturnType<typeof vi.fn>;
    buildConflictDisplay: ReturnType<typeof vi.fn>;
    handleConflict: ReturnType<typeof vi.fn>;
};

export function createMockSyncDataHandlerService(
  overrides: Partial<MockSyncDataHandlerService> = {},
): MockSyncDataHandlerService {
  return {
    fullSync: vi.fn(() => of(void 0)),
    pullChanges: vi.fn(() => of(void 0)),
    applyChanges: vi.fn(() => of(void 0)),
    handleDelete: vi.fn(),
    fetchCards: vi.fn(() => of(void 0)),
    fetchDeck: vi.fn(() => of(void 0)),
    fetchProgress: vi.fn(() => of(void 0)),
    handleRefresh: vi.fn(() => of(void 0)),
    refreshDecksFromSync: vi.fn(() => of(void 0)),
    refreshCardsFromSync: vi.fn(() => of(void 0)),
    refreshProgressFromSync: vi.fn(() => of(void 0)),
    getLatestSequence: vi.fn(),
    buildConflictDisplay: vi.fn(() => ({
        items: [],
      })),
    handleConflict: vi.fn(() => of(void 0)),
    ...overrides,
  };
}