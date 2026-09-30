import { CardProgress, CardProgressDto } from "../../app/features/card-progress/models";

export function createProgress(
  overrides: Partial<CardProgress> = {}
): CardProgress {
  return {
    id: crypto.randomUUID(),
    cardId: crypto.randomUUID(),
    deckId: crypto.randomUUID(),
    deckListId: crypto.randomUUID(),
    lastReviewed: null,
    nextReview: new Date(),
    interval: 1,
    intervalUnit: "Minutes",
    reviewCount: 0,
    version: 1,
    ...overrides,
  };
}

export function createProgressDto(
  overrides: Partial<CardProgressDto> = {}
): CardProgressDto {
  return {
    id: crypto.randomUUID(),
    cardId: crypto.randomUUID(),
    deckId: crypto.randomUUID(),
    deckListId: crypto.randomUUID(),
    lastReviewed: null,
    nextReview: new Date().toISOString(),
    interval: 1,
    intervalUnit: "Minutes",
    reviewCount: 0,
    version: 1,
    ...overrides,
  };
}