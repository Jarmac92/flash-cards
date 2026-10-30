import { CardProgress } from "../../features/card-progress/models";
import { FlashCard, CardBlock, ImageBlob } from "../../features/cards/models";
import { DeckCard } from "../../features/deck-cards/models";
import { DeckChild } from "../../features/deck-children/models";
import { Deck } from "../../features/decks/models";
import { AppSetting, OfflineRequest } from "../models";

export type DbKey = string | number | Date | Array<string | number | Date>;

export interface DbTables {
  cards: FlashCard;
  blocks: CardBlock;
  progress: CardProgress;
  deckCards: DeckCard;
  deckChildren: DeckChild;
  decks: Deck;
  settings: AppSetting;
  queue: OfflineRequest;
  images: ImageBlob;
}

export type StoreName = keyof DbTables;
