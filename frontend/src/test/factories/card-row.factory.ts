import { DisplayCard } from "../../app/features/cards/display";
import { createBlock } from "./block.factory";
import { createCard } from "./card.factory";

export function createCardRow(
  overrides: Partial<DisplayCard> = {}
): DisplayCard {
const card = overrides.card ?? createCard();
  return {
    card: card,
    blocks: overrides.blocks ?? [
        createBlock({cardId: card.id}),
        createBlock({cardId: card.id, side: 'Back'})
    ],
    decksAssigned: overrides.decksAssigned ?? [],
  };
}