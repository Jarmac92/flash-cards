import { DeckCard } from "../../app/core/models";

export function createDeckCard(
  overrides: Partial<DeckCard> = {}
): DeckCard {
  return {
    cardId: crypto.randomUUID(),
    deckId: crypto.randomUUID(),
    position: 0,
    difficulty: 'Easy',
    ...overrides,
  };
}