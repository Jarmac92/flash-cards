import { Deck } from "../../app/features/decks/models";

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