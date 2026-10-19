import { ResetProgressRequest } from '../../app/features/card-progress/api';

export function createResetProgressRequest(
  overrides: Partial<ResetProgressRequest> = {},
): ResetProgressRequest {
  return {
    deckId: crypto.randomUUID(),
    deckListId: crypto.randomUUID(),
    nextReview: new Date(),
    ...overrides,
  };
}
