import { FlashCard, FlashCardDto } from "../../app/features/cards/models";

export const mockCard : FlashCard = {
  id: 'card-1',
  name: 'Test Card',
  createdAt: new Date(),
  updatedAt: new Date(),
  deletedAt: null,
};

export const mockCardDto: FlashCardDto = 
{
    id: 'card-1',
    name: 'Test Card',
    createdAt: mockCard.createdAt.toISOString(),
    updatedAt: mockCard.updatedAt.toISOString(),
    deletedAt: null
}

export const mockCardDto2: FlashCardDto = 
{
    id: 'card-2',
    name: 'Test Card',
    createdAt: '',
    updatedAt: '',
    deletedAt: ''
}