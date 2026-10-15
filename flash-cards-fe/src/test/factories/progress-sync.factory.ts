import { CardProgressSync } from "../../app/features/card-progress/api";
import { createProgressDto } from "./card-progress.factory";

export function createCardProgressSync(
  overrides: Partial<CardProgressSync> = {}
): CardProgressSync {
  return {
    progresses: [createProgressDto()],
    ...overrides,
  };
}