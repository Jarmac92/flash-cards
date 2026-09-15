import { CardProgressSync } from "../../app/features/card-progress/api";
import { mockProgressDto } from "../data";

export function createCardProgressSync(
  overrides: Partial<CardProgressSync> = {}
): CardProgressSync {
  return {
    progresses: [mockProgressDto],
    ...overrides,
  };
}