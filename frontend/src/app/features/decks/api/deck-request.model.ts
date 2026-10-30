import { DeckCard } from "../../deck-cards/models";
import { DeckChild } from "../../deck-children/models";
import { Deck } from "../models";

export interface DeckRequest
{
    deck: Deck;
    deckCards: DeckCard[];
    deckChildren: DeckChild[];
}