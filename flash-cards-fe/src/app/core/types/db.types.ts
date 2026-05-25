import { CardBlock, CardProgress, Deck, DeckCard, DeckChild, FlashCard } from '../models';

export type DbKey = string | number | Date | Array<string | number | Date>;

export interface DbTables {
  cards: FlashCard;
  blocks: CardBlock;
  progress: CardProgress;
  deckCards: DeckCard;
  deckChildren: DeckChild;
  deck: Deck;
}

export type StoreName = keyof DbTables;
