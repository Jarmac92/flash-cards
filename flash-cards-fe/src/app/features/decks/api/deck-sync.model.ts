import { DeckCard } from "../../deck-cards/models";
import { DeckChild } from "../../deck-children/models";
import { DeckDto } from "../models";

export interface DeckSync
{
    deck: DeckDto;
    deckCards: DeckCard[];
    deckChildren: DeckChild[];
    sequence?: number;
}