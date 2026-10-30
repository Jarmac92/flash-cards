import { DeckCard } from "../../deck-cards/models";
import { CardBlock, FlashCard } from "../models";

export interface CardRequest
{
    card: FlashCard;
    blocks: CardBlock[];
    deckCards: DeckCard[];
}