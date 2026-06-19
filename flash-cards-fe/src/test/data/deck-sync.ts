import { DeckSync } from "../../app/core/models";
import { mockDeckDto } from "./deck";
import { mockDeckCards } from "./deck-cards";

export const mockDeckSync: DeckSync = {
  deck: mockDeckDto,
  deckCards: mockDeckCards,
  sequence: 9,
};

export const mockDeckSyncs = [mockDeckSync];