import { of } from "rxjs";

type MockDeckStateService = {
  replaceDeckCardsTx: ReturnType<typeof vi.fn>;
  replaceDeckChildrenTx: ReturnType<typeof vi.fn>;
  replaceCardDeckCardsTx: ReturnType<typeof vi.fn>;
};

export function createMockDeckStateService(
  overrides: Partial<MockDeckStateService> = {},
): MockDeckStateService {
  return {
    replaceDeckCardsTx: vi.fn(),
    replaceDeckChildrenTx: vi.fn(),
    replaceCardDeckCardsTx: vi.fn(),

    ...overrides,
  };
}