import { DeckSync } from "../../app/features/decks/api";
import { mockDeckDto } from "./deck";
import { mockDeckCards } from "./deck-cards";
import { mockDeckChildren } from "./deck-children";

export const mockDeckSync: DeckSync = {
  deck: mockDeckDto,
  deckCards: mockDeckCards,
  deckChildren: mockDeckChildren,
  sequence: 9,
};

export const mockDeckSyncs = [mockDeckSync];