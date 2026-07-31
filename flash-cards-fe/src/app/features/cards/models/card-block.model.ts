export interface CardBlock {
    id: string;
    cardId: string;
    side: 'Front' | 'Back';
    type: 'Text' | 'Image' | 'Markup';
    textValue: string | null;
    imageId: string | null;
}

export const CardBlockTextLength = 10000;
export const CardBlockMarkupLength = 20000;