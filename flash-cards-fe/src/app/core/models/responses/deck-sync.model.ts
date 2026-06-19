import { DeckCard } from "../deck-card.model";
import { DeckDto } from "../deck.model";

export interface DeckSync
{
    deck: DeckDto,
    deckCards: DeckCard[],
    sequence?: number
}