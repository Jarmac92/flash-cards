export interface DeckCard {
    deckId: string;
    cardId: string;
    position: number;
    difficulty: 'Easy' | 'Medium' | 'Hard';
}