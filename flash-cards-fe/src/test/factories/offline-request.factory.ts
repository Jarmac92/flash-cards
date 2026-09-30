import { ConflictOfflineRequest, FailedOfflineRequest, PendingOfflineRequest } from "../../app/core/models";

export function createPendingRequest(
    overrides: Partial<PendingOfflineRequest> = {}
): PendingOfflineRequest {
    return {
      id: crypto.randomUUID(),
      method: 'POST',
      path: 'cards',
      payload: {},
      createdAt: new Date(),
      queueStatus: 'Pending',
      displayName: 'Test Card',
      displayOperation: 'Edit Card',
      ...overrides
    };
  }

export function createConflictRequest(
    overrides: Partial<ConflictOfflineRequest> = {}
): ConflictOfflineRequest {
    return {
      id: crypto.randomUUID(),
      method: 'PUT',
      path: 'card/edit',
      payload: {},
      createdAt: new Date(),
      queueStatus: 'Conflict',
      displayName: 'Test Card',
      displayOperation: 'Edit Card',
      error: {
        title: 'Conflict',
        status: 409,
        serverValue: {},
      },
      ...overrides
    };
  }

export function createFailedRequest(
    overrides: Partial<FailedOfflineRequest> = {}
): FailedOfflineRequest {
    return {
      id: crypto.randomUUID(),
      method: 'PUT',
      path: 'cards',
      payload: {},
      createdAt: new Date(),
      queueStatus: 'Failed',
      displayName: 'Test Card',
      displayOperation: 'Edit Card',
      error: {
        title: 'Conflict',
        status: 409,
      },
      ...overrides
    };
  }