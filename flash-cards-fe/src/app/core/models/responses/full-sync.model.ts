import { CardProgressDto } from "../../../features/card-progress/models";
import { CardBlock, FlashCardDto } from "../../../features/cards/models";
import { DeckCard } from "../../../features/deck-cards/models";
import { DeckChild } from "../../../features/deck-children/models";
import { DeckDto } from "../../../features/decks/models";

export interface FullSync
{
    cards: FlashCardDto[];
    blocks: CardBlock[];
    decks: DeckDto[];
    deckCards: DeckCard[];
    deckChildren: DeckChild[];
    cardProgresses: CardProgressDto[];
    sequence: number;
}