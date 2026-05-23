export interface CardProgress {
  cardId: string;
  deckId: string;
  deckListId: string | null;
  lastReviewed: Date | null;
  nextReview: Date;
  interval: number;
  intervalUnit: 'Minutes' | 'Hours' | 'Days';
  reviewCount: number;
}

export interface CardProgressDto {
  cardId: string;
  deckId: string;
  deckListId: string | null;
  lastReviewed: string | null;
  nextReview: string;
  interval: number;
  intervalUnit: 'Minutes' | 'Hours' | 'Days';
  reviewCount: number;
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
