import { from, of } from "rxjs";

type MockTransaction = {
  put: ReturnType<typeof vi.fn>;
  add: ReturnType<typeof vi.fn>;
  delete: ReturnType<typeof vi.fn>;
  bulkPut: ReturnType<typeof vi.fn>;
  bulkAdd: ReturnType<typeof vi.fn>;
  bulkDelete: ReturnType<typeof vi.fn>;
};

type MockDbService = {
  get: ReturnType<typeof vi.fn>;
  getAll: ReturnType<typeof vi.fn>;
  add: ReturnType<typeof vi.fn>;
  bulkAdd: ReturnType<typeof vi.fn>;
  put: ReturnType<typeof vi.fn>;
  bulkPut: ReturnType<typeof vi.fn>;
  delete: ReturnType<typeof vi.fn>;
  bulkDelete: ReturnType<typeof vi.fn>;
  transaction: ReturnType<typeof vi.fn>;
  watchAll: ReturnType<typeof vi.fn>;
  watchAllCombined: ReturnType<typeof vi.fn>;
  tx: MockTransaction;
};

export function createMockDbService(
  overrides: Partial<MockDbService> = {},
): MockDbService {
  const tx: MockTransaction = {
    put: vi.fn().mockResolvedValue(void 0),
    add: vi.fn().mockResolvedValue(void 0),
    delete: vi.fn().mockResolvedValue(void 0),
    bulkPut: vi.fn().mockResolvedValue(void 0),
    bulkAdd: vi.fn().mockResolvedValue(void 0),
    bulkDelete: vi.fn().mockResolvedValue(void 0),
  };

  return {
    get: vi.fn(() => of(void 0)),
    getAll: vi.fn(() => of(void 0)),
    add: vi.fn(() => of(void 0)),
    bulkAdd: vi.fn(() => of(void 0)),
    put: vi.fn(() => of(void 0)),
    bulkPut: vi.fn(() => of(void 0)),
    delete: vi.fn(() => of(void 0)),
    bulkDelete: vi.fn(() => of(void 0)),

    transaction: vi.fn((_tables, callback) =>
      from(callback(tx)),
    ),

    watchAll: vi.fn(() => of(void 0)),
    watchAllCombined: vi.fn(() => of(void 0)),

    tx,
    ...overrides,
  };
}