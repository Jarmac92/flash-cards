import { DeckChild } from "../../app/features/deck-children/models";

export function createDeckChild(
  overrides: Partial<DeckChild> = {}
): DeckChild {
  return {
    parentDeckId: crypto.randomUUID(),
    childDeckId: crypto.randomUUID(),
    ...overrides,
  };
}