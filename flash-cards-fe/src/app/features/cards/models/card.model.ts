export interface FlashCard {
  id: string;
  name: string;
  createdAt: Date;
  updatedAt: Date;
  deletedAt: Date | null;
  version: number;
}

export interface FlashCardDto {
  id: string;
  name: string
  createdAt: string;
  updatedAt: string;
  deletedAt: string | null;
  version: number;
}

export const FlashCardMapper = {
  fromDto(dto: FlashCardDto): FlashCard {
    return {
      ...dto,
      createdAt: new Date(dto.createdAt),
      updatedAt: new Date(dto.updatedAt),
      deletedAt: dto.deletedAt ? new Date(dto.deletedAt) : null
    };
  },

  toDto(model: FlashCard): FlashCardDto {
    return {
      ...model,
      createdAt: model.createdAt.toISOString(),
      updatedAt: model.updatedAt.toISOString(),
      deletedAt: model.deletedAt?.toISOString() ?? null
    };
  }
};

export const FlashCardNameLength = 100;