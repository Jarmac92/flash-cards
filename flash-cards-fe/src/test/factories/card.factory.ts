import { FlashCard } from "../../app/core/models";

export function createCard(
  overrides: Partial<FlashCard> = {}
): FlashCard {
  return {
    id: crypto.randomUUID(),
    name: 'Default Card',
    createdAt: new Date(),
    updatedAt: new Date(),
    deletedAt: null,
    ...overrides,
  };
}