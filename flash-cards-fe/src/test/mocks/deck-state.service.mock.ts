import { of } from "rxjs";

type MockDeckStateService = {
  replaceDeckCards: ReturnType<typeof vi.fn>;
  replaceDeckChildren: ReturnType<typeof vi.fn>;
  replaceDeckCardsTx: ReturnType<typeof vi.fn>;
  replaceDeckChildrenTx: ReturnType<typeof vi.fn>;
  replaceCardDeckCardsTx: ReturnType<typeof vi.fn>;
};

export function createMockDeckStateService(
  overrides: Partial<MockDeckStateService> = {},
): MockDeckStateService {
  return {
    replaceDeckCards: vi.fn(() => of(undefined)),
    replaceDeckChildren: vi.fn(() => of(undefined)),
    replaceDeckCardsTx: vi.fn(),
    replaceDeckChildrenTx: vi.fn(),
    replaceCardDeckCardsTx: vi.fn(),

    ...overrides,
  };
}