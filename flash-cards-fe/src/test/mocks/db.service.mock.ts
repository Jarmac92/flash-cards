import { of } from "rxjs";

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
};

export function createMockDbService(
    overrides: Partial<MockDbService> = {}
) : MockDbService {
  return {
    get: vi.fn(() => of(void 0)),
    getAll: vi.fn(() => of(void 0)),
    add: vi.fn(() => of(void 0)),
    bulkAdd: vi.fn(() => of(void 0)),
    put: vi.fn(() => of(void 0)),
    bulkPut: vi.fn(() => of(void 0)),
    delete: vi.fn(() => of(void 0)),
    bulkDelete: vi.fn(() => of(void 0)),
    transaction: vi.fn(() => of(void 0)),
    watchAll: vi.fn(() => of(void 0)),
    ...overrides
  };
}
