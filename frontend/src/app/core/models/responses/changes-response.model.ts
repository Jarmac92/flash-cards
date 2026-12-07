import { SyncChangeDto } from "../sync-change.model";

export interface ChangesResponse {
    changes: SyncChangeDto[];
    needFullSync: boolean;
}