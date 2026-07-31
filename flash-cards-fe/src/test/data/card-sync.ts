import { CardSync } from "../../app/features/cards/api";
import { mockBlocks, mockBlocks2 } from "./blocks";
import { mockCardDto, mockCardDto2 } from "./cards";
import { mockDeckCards, mockDeckCards2 } from "./deck-cards";

export const mockCardSync: CardSync = {
  card: mockCardDto,
  blocks: mockBlocks,
  deckCards: mockDeckCards,
  sequence: 12,
};

export const mockCardSync2: CardSync = {
  card: mockCardDto2,
  blocks: mockBlocks2,
  deckCards: mockDeckCards2,
  sequence: 13,
};

export const mockCardSyncs = [mockCardSync, mockCardSync2];