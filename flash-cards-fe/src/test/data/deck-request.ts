import { DeckRequest } from "../../app/features/decks/api/deck-request.model"
import { mockDeck } from "./deck"
import { mockDeckCards } from "./deck-cards"
import { mockDeckChildren } from "./deck-children"

export const mockDeckRequest: DeckRequest = {
    deck: mockDeck,
    deckCards: mockDeckCards,
    deckChildren: mockDeckChildren
}

export const mockDeckRequestEmptyDeckCards: DeckRequest = {
    deck: mockDeck,
    deckCards: [],
    deckChildren: mockDeckChildren
}

export const mockDeckRequestEmptyDeckChildren: DeckRequest = {
    deck: mockDeck,
    deckCards: mockDeckCards,
    deckChildren: []
}