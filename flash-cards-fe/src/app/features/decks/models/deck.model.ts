export interface Deck {
    id: string;
    name: string;
    description: string | null;
    type: DeckType;
    createdAt: Date;
    updatedAt: Date;
    deletedAt: Date | null;
    version: number;
}

export interface DeckDto {
    id: string;
    name: string;
    description: string | null;
    type: DeckType;
    createdAt: string;
    updatedAt: string;
    deletedAt: string | null;
    version: number;
}

export const DeckMapper = {
    fromDto(dto: DeckDto) : Deck {
        return {
            ...dto,
            createdAt: new Date(dto.createdAt),
            updatedAt: new Date(dto.updatedAt),
            deletedAt: dto.deletedAt ? new Date(dto.deletedAt) : null
        }
    },

    toDto(model: Deck) : DeckDto {
        return {
            ...model,
            createdAt: model.createdAt.toISOString(),
            updatedAt: model.updatedAt.toISOString(),
            deletedAt: model.deletedAt?.toISOString() ?? null
        }
    }
}

export type DeckType = 'Deck' | 'DeckList';

export const DeckTypeLabels: Record<DeckType, string> = {
  Deck: 'Deck',
  DeckList: 'Deck List',
};

export const DeckNameMaxLength = 100;
export const DeckDescriptionMaxLength = 1000;