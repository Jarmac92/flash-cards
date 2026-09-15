import { Deck, DeckDto } from "../../app/features/decks/models";

export function createDeck(
  overrides: Partial<Deck> = {}
): Deck {
  return {
    id: crypto.randomUUID(),
    name: 'Default Deck',
    description: 'Test Deck Description',
    type: 'Deck',
    createdAt: new Date(),
    updatedAt: new Date(),
    deletedAt: null,
    ...overrides,
  };
}

export function createDeckDto(
  overrides: Partial<DeckDto> = {}
): DeckDto {
  return {
    id: crypto.randomUUID(),
    name: 'Default Deck',
    description: 'Test Deck Description',
    type: 'Deck',
    createdAt: new Date().toISOString(),
    updatedAt: new Date().toISOString(),
    deletedAt: null,
    ...overrides,
  };
}