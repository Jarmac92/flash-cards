export interface Deck {
    id: string;
    name: string;
    description: string | null;
    type: 'Deck' | 'DeckList';
    createdAt: Date;
    updatedAt: Date;
    deletedAt: Date | null;
}

export interface DeckDto {
    id: string;
    name: string;
    description: string | null;
    type: 'Deck' | 'DeckList';
    createdAt: string;
    updatedAt: string;
    deletedAt: string | null;
}

export const CardDeckMapper = {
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