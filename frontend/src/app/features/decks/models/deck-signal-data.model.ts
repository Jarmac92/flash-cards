import { DeckType } from "./deck.model";

export interface DeckData {
  name: string;
  description: string;
  type: DeckType;
  cards: DeckCardData[];
  deckChildren: string[];
}

export interface DeckCardData {
  id: string;
  name: string;
  position: number;
  difficulty: 'Easy' | 'Medium' | 'Hard';
}