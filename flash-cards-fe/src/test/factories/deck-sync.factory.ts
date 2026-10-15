import { DeckSync } from "../../app/features/decks/api";
import { createDeckCard } from "./deck-card.factory";
import { createDeckChild } from "./deck-child.factory";
import { createDeckDto } from "./deck.factory";

export function createDeckSync(
  overrides: Partial<DeckSync> = {}
): DeckSync {
  const deckId = crypto.randomUUID();

  return {
    deck: createDeckDto({id: deckId}),
    deckCards: [createDeckCard({deckId: deckId})],
    deckChildren: [createDeckChild({parentDeckId: deckId})],
    ...overrides,
  };
}