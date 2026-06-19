import { CardBlock } from "../card-block.model";
import { FlashCardDto } from "../card.model";
import { DeckCard } from "../deck-card.model";

export interface CardSync
{
    card: FlashCardDto;
    blocks: CardBlock[];
    deckCards: DeckCard[];
    sequence?: number;
}