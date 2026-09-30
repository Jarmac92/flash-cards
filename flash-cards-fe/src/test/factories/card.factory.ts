import { FlashCard, FlashCardDto } from "../../app/features/cards/models";

export function createCard(
  overrides: Partial<FlashCard> = {}
): FlashCard {
  return {
    id: crypto.randomUUID(),
    name: 'Default Card',
    createdAt: new Date(),
    updatedAt: new Date(),
    deletedAt: null,
    version: 1,
    ...overrides,
  };
}

export function createCardDto(
  overrides: Partial<FlashCardDto> = {}
): FlashCardDto {
  return {
    id: crypto.randomUUID(),
    name: 'Default Card',
    createdAt: new Date().toISOString(),
    updatedAt: new Date().toISOString(),
    deletedAt: null,
    version: 1,
    ...overrides,
  };
}