import { Deck, DeckDto } from "../../app/features/decks/models"

export const mockDeck : Deck = {
    id: 'deck-1',
    name: 'Default Deck',
    description: 'Mock Test Deck',
    type: 'Deck',
    createdAt: new Date(),
    updatedAt: new Date(),
    deletedAt: null,
    version: 1
}

export const mockDeckDto : DeckDto = {
    id: 'deck-1',
    name: 'Default Deck',
    description: 'Mock Test Deck',
    type: 'Deck',
    createdAt: mockDeck.createdAt.toISOString(),
    updatedAt: mockDeck.updatedAt.toISOString(),
    deletedAt: null,
    version: 1
}

export const mockDeck2 : Deck = {
    id: 'deck-2',
    name: 'Default Deck',
    description: 'Mock Test Deck',
    type: 'Deck',
    createdAt: new Date(),
    updatedAt: new Date(),
    deletedAt: null,
    version: 1
}