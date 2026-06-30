import { DeckCard } from "../../deck-cards/models";
import { DeckDto } from "../models";

export interface DeckSync
{
    deck: DeckDto,
    deckCards: DeckCard[],
    sequence?: number
}