import { Deck, DeckDto } from "../../app/core/models";

export const mockDeck : Deck = {
    id: 'deck-1',
    name: 'Default Deck',
    description: 'Mock Test Deck',
    type: 'Deck',
    createdAt: new Date(),
    updatedAt: new Date(),
    deletedAt: null
}

export const mockDeckDto : DeckDto = {
    id: 'deck-1',
    name: 'Default Deck',
    description: 'Mock Test Deck',
    type: 'Deck',
    createdAt: mockDeck.createdAt.toISOString(),
    updatedAt: mockDeck.updatedAt.toISOString(),
    deletedAt: null
}