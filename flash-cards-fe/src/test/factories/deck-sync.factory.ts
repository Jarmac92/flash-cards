import { DeckSync } from "../../app/features/decks/api";
import { mockDeckCards, mockDeckChildren, mockDeckDto } from "../data";

export function createDeckSync(
  overrides: Partial<DeckSync> = {}
): DeckSync {
  return {
    deck: mockDeckDto,
    deckCards: mockDeckCards,
    deckChildren: mockDeckChildren,
    ...overrides,
  };
}