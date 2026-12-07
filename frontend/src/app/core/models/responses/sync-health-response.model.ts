export interface SyncHealthResponseDto
{
    serverSequence: number;
    serverTime: string;
    syncNeeded: boolean;
    version: string;
}

export interface SyncHealthResponse
{
    serverSequence: number;
    serverTime: Date;
    syncNeeded: boolean;
    version: string;
}

export const SyncHealthResponseMapper = {
  fromDto(dto: SyncHealthResponseDto): SyncHealthResponse {
    return {
      ...dto,
      serverTime: new Date(dto.serverTime),
    };
  }
};