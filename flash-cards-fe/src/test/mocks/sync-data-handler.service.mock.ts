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
    fullSync: vi.fn(() => of(undefined)),
    pullChanges: vi.fn(() => of(undefined)),
    applyChanges: vi.fn(() => of(undefined)),
    handleDelete: vi.fn(),
    fetchCards: vi.fn(() => of(undefined)),
    fetchDeck: vi.fn(() => of(undefined)),
    fetchProgress: vi.fn(() => of(undefined)),
    handleRefresh: vi.fn(() => of(undefined)),
    refreshDecksFromSync: vi.fn(() => of(undefined)),
    refreshCardsFromSync: vi.fn(() => of(undefined)),
    refreshProgressFromSync: vi.fn(() => of(undefined)),
    getLatestSequence: vi.fn(),
    buildConflictDisplay: vi.fn(() => ({
        items: [],
      })),
    handleConflict: vi.fn(() => of(undefined)),
    ...overrides,
  };
}