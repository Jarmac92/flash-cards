export interface SyncHealthResponseDto
{
    serverSequence: number;
    serverTime: string;
    syncNeeded: boolean;
}

export interface SyncHealthResponse
{
    serverSequence: number;
    serverTime: Date;
    syncNeeded: boolean;
}

export const SyncHealthResponseMapper = {
  fromDto(dto: SyncHealthResponseDto): SyncHealthResponse {
    return {
      ...dto,
      serverTime: new Date(dto.serverTime),
    };
  }
};