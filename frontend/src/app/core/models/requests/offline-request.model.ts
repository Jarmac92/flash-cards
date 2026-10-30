import { ApiProblem, ConflictProblem } from '../responses';

interface OfflineRequestBase {
  id: string;
  method: 'POST' | 'PUT' | 'PATCH' | 'DELETE';
  path: string;
  payload: unknown;
  createdAt: Date;
  displayName: string;
  displayOperation: string;
}

export interface PendingOfflineRequest extends OfflineRequestBase {
  queueStatus: 'Pending';
  error?: never;
}

export interface FailedOfflineRequest extends OfflineRequestBase {
  queueStatus: 'Failed';
  error: ApiProblem;
}

export interface ConflictOfflineRequest extends OfflineRequestBase {
  queueStatus: 'Conflict';
  error: ConflictProblem<unknown>;
}

export type OfflineRequest = PendingOfflineRequest | FailedOfflineRequest | ConflictOfflineRequest;

export function getDisplayNames(requestNames: string[]): string {
  if (requestNames.length <= 3) {
    return requestNames.join(', ');
  }

  return `${requestNames.slice(0, 3).join(', ')} +${requestNames.length - 3} more`;
}
