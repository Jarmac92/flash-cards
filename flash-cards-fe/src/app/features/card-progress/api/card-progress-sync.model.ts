import { CardProgressDto } from "../models";

export interface CardProgressSync
{
    progresses: CardProgressDto[];
    sequence?: number;
}