import { SyncChange } from "../../app/core/models";

export function createSyncChange(
  overrides: Partial<SyncChange> = {}
): SyncChange {
  return {
    entityType: "FlashCard",
    entityId: crypto.randomUUID(),
    changedAt: new Date(),
    operation: 'Create',
    sequence: 5,
    ...overrides,
  };
}