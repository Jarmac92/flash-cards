import { DeckRequest } from "../../app/features/decks/api/deck-request.model";
import { createDeck } from "./deck.factory";

export function createDeckRequest(
  overrides: Partial<DeckRequest> = {}
): DeckRequest {
  return {
    deck: createDeck(),
    deckChildren: [],
    deckCards: [],

    ...overrides
  };
}