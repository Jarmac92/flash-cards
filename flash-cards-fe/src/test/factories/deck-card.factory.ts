import { DeckCard } from "../../app/features/deck-cards/models";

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