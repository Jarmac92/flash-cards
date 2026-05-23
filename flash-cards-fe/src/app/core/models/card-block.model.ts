export interface CardBlock {
    id: string;
    cardId: string;
    side: 'Front' | 'Back';
    type: 'Text' | 'Image' | 'Markup';
    textValue: string | null;
    blobValue: string | null;
    mimeType: string | null;
}