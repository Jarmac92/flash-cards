import { CardProgressSync } from "../../features/card-progress/api";
import { CardSync } from "../../features/cards/api";
import { DeckSync } from "../../features/decks/api";

export type SyncData = CardSync | DeckSync | CardProgressSync;