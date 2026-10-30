import { CardProgressSync } from "../../features/card-progress/api";
import { CardProgressDto } from "../../features/card-progress/models";
import { CardSync } from "../../features/cards/api";
import { DeckSync } from "../../features/decks/api";
import { SyncChange } from "./sync-change.model";

export interface ApplySyncs
{
    cards: CardSync[];
    decks: DeckSync[];
    progress: CardProgressDto[];
    deletes: SyncChange[];
}