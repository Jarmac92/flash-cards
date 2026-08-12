import { ResetProgressRequest } from "../../app/features/card-progress/api";
import { mockProgress } from "./progress";

export const mockResetRequest: ResetProgressRequest = {
    deckId: mockProgress.deckId,
    deckListId: mockProgress.deckListId,
    nextReview: new Date()
}