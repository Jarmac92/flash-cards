import { Deck } from "../../app/core/models";

export function createDeck(
  overrides: Partial<Deck> = {}
): Deck {
  return {
    id: crypto.randomUUID(),
    name: 'Default Deck',
    description: 'Test Deck Description',
    type: 'Deck',
    createdAt: new Date(),
    updatedAt: new Date(),
    deletedAt: null,
    ...overrides,
  };
}