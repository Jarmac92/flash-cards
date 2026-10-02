import { CardSync } from "../../app/features/cards/api";
import { mockBlocks, mockCardDto, mockDeckCards } from "../data";

export function createCardSync(
  overrides: Partial<CardSync> = {}
): CardSync {
  return {
    card: mockCardDto,
    blocks: mockBlocks,
    deckCards: mockDeckCards,
    ...overrides,
  };
}