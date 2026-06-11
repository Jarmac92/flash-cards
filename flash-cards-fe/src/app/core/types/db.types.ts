import { AppSetting, CardBlock, CardProgress, Deck, DeckCard, DeckChild, FlashCard, ImageBlob, OfflineRequest } from '../models';

export type DbKey = string | number | Date | Array<string | number | Date>;

export interface DbTables {
  cards: FlashCard;
  blocks: CardBlock;
  progress: CardProgress;
  deckCards: DeckCard;
  deckChildren: DeckChild;
  deck: Deck;
  settings: AppSetting;
  queue: OfflineRequest;
  images: ImageBlob;
}

export type StoreName = keyof DbTables;
