import { CardBlock } from "../card-block.model";
import { FlashCard } from "../card.model";
import { DeckCard } from "../deck-card.model";

export interface CardRequest
{
    card: FlashCard;
    blocks: CardBlock[];
    deckCards: DeckCard[];
}