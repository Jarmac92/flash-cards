import { CardProgressDto } from "../../app/features/card-progress/models";
import { createProgress } from "../factories/card-progress.factory";

export const mockProgress = createProgress();

export const mockProgressDto : CardProgressDto = {
    id: mockProgress.id,
    cardId: mockProgress.cardId,
    deckId: mockProgress.deckId,
    deckListId: mockProgress.deckListId,
    lastReviewed: mockProgress.lastReviewed?.toISOString() ?? null,
    nextReview: mockProgress.nextReview.toISOString(),
    interval: mockProgress.interval,
    intervalUnit: mockProgress.intervalUnit,
    reviewCount: mockProgress.reviewCount,
    version: 1
}