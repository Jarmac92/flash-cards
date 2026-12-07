import { CardRequest } from "../../app/features/cards/api";
import { createBlock } from "./block.factory";
import { createCard } from "./card.factory";

export function createCardRequest(
  overrides: Partial<CardRequest> = {}
): CardRequest {
  return {
    card: createCard(),
    blocks: [
      createBlock({ side: 'Front', textValue: 'Front text' }),
      createBlock({ side: 'Back', textValue: 'Back text' }),
    ],
    deckCards: [],

    ...overrides
  };
}