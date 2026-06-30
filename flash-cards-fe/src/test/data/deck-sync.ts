import { DeckSync } from "../../app/features/decks/api";
import { mockDeckDto } from "./deck";
import { mockDeckCards } from "./deck-cards";

export const mockDeckSync: DeckSync = {
  deck: mockDeckDto,
  deckCards: mockDeckCards,
  sequence: 9,
};

export const mockDeckSyncs = [mockDeckSync];