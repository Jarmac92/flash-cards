import { CardSync } from "../../app/features/cards/api";
import { createBlock } from "./block.factory";
import { createCardDto } from "./card.factory";
import { createDeckCard } from "./deck-card.factory";

export function createCardSync(
  overrides: Partial<CardSync> = {}
): CardSync {
  const cardId = crypto.randomUUID();

  return {
    card: createCardDto({id: cardId}),
    blocks: [createBlock({cardId: cardId}), createBlock({cardId: cardId, side: 'Back'})],
    deckCards: [createDeckCard({cardId: cardId})],
    sequence: 1,
    ...overrides,
  };
}