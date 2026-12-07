export interface CardData {
  name: string;
  frontType: 'Text' | 'Image' | 'Markup';
  frontTextValue: string;
  backType: 'Text' | 'Image' | 'Markup';
  backTextValue: string;
  decks: string[];
}