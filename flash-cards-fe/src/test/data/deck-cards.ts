import { DeckCard } from "../../app/features/deck-cards/models";

export const mockDeckCard1 : DeckCard = {
    cardId: 'card-1',
    deckId: 'deck-1',
    position: 0,
    difficulty: 'Easy'
};

export const mockDeckCard2 : DeckCard = {
    cardId: 'card-1',
    deckId: 'deck-2',
    position: 1,
    difficulty: 'Medium'
};

export const mockDeckCards = [mockDeckCard1, mockDeckCard2];

export const mockDeckCard3 : DeckCard = {
    cardId: 'card-2',
    deckId: 'deck-3',
    position: 0,
    difficulty: 'Easy'
};

export const mockDeckCard4 : DeckCard = {
    cardId: 'card-2',
    deckId: 'deck-4',
    position: 1,
    difficulty: 'Medium'
};

export const mockDeckCards2 = [mockDeckCard3, mockDeckCard4];