import { CardProgressSync } from "../../app/features/card-progress/api";
import { mockProgressDto } from "./progress";

export const mockProgressSync : CardProgressSync = {
    progresses: [mockProgressDto],
    sequence: 9
}