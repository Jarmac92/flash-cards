import { CardRequest } from "../../app/core/models";
import { mockBlocks } from "./blocks";
import { mockCard } from "./cards";
import { mockDeckCards } from "./deck-cards";

export const mockCardRequest: CardRequest = {
    card: mockCard,
    blocks: mockBlocks,
    deckCards: mockDeckCards
}

export const mockCardRequestEmptyDeckCards: CardRequest = {
    card: mockCard,
    blocks: mockBlocks,
    deckCards: []
}