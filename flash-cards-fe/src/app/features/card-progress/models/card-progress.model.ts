export interface CardProgress {
  id: string;
  cardId: string;
  deckId: string;
  deckListId: string;
  lastReviewed: Date | null;
  nextReview: Date;
  interval: number;
  intervalUnit: 'Minutes' | 'Hours' | 'Days';
  reviewCount: number;
  version: number;
}

export interface CardProgressDto {
  id: string;
  cardId: string;
  deckId: string;
  deckListId: string;
  lastReviewed: string | null;
  nextReview: string;
  interval: number;
  intervalUnit: 'Minutes' | 'Hours' | 'Days';
  reviewCount: number;
  version: number;
}

export const CardProgressMapper = {
  fromDto(dto: CardProgressDto): CardProgress {
    return {
      ...dto,
      lastReviewed: dto.lastReviewed ? new Date(dto.lastReviewed) : null,
      nextReview: new Date(dto.nextReview),
    };
  },

  toDto(model: CardProgress): CardProgressDto {
    return {
      ...model,
      lastReviewed: model.lastReviewed?.toISOString() ?? null,
      nextReview: model.nextReview.toISOString(),
    };
  },
};

/**
 * Used for deckListId to track progress on a deck that is not apart of a deck list. Avoids null in the composite key.
 */
export enum DeckContext {
  DeckOnly = "00000000-0000-0000-0000-000000000000"
}
