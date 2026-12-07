import { DeckCard } from "../../deck-cards/models";
import { CardBlock, FlashCardDto } from "../models";

export interface CardSync
{
    card: FlashCardDto;
    blocks: CardBlock[];
    deckCards: DeckCard[];
    sequence?: number;
}