export interface OfflineRequest
{
    id: string;
    method: 'POST' | 'PUT' | 'PATCH' | 'DELETE';
    path: string;
    payload: unknown;
    createdAt: Date;
    status: 'Pending' | 'Failed' | 'Conflict';
}