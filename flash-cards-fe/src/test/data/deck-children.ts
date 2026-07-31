import { DeckChild } from "../../app/features/deck-children/models";

export const mockDeckChild1 : DeckChild = {
    parentDeckId: 'deck-1',
    childDeckId: 'child-1'
};

export const mockDeckChild2 : DeckChild = {
    parentDeckId: 'deck-1',
    childDeckId: 'child-2'
};

export const mockDeckChildren = [mockDeckChild1, mockDeckChild2];