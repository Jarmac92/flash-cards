import { ReviewProgressRequest } from "../../app/features/card-progress/api";
import { createProgress } from "./card-progress.factory";

export function createReviewProgressRequest(
    overrides: Partial<ReviewProgressRequest> = {}
): ReviewProgressRequest {
    return {
      progress: createProgress(),
      ...overrides
    };
  }