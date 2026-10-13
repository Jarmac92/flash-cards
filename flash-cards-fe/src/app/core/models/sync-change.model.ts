export interface SyncChangeDto
{
    sequence: number;
    entityType: 'CardBlock' | 'CardProgress' | 'Deck' | 'DeckCard' | 'DeckChild' | 'FlashCard';
    entityId: string;
    operation: 'Create' | 'Update' | 'Delete';
    changedAt: string;
}

export interface SyncChange
{
    sequence: number;
    entityType: 'CardBlock' | 'CardProgress' | 'Deck' | 'DeckCard' | 'DeckChild' | 'FlashCard';
    entityId: string;
    operation: 'Create' | 'Update' | 'Delete';
    changedAt: Date;
}

export const SyncChangeMapper = {
  fromDto(dto: SyncChangeDto): SyncChange {
    return {
      ...dto,
      changedAt: new Date(dto.changedAt)
    };
  },

  toDto(model: SyncChange): SyncChangeDto {
    return {
      ...model,
      changedAt: model.changedAt.toISOString()
    };
  },
};