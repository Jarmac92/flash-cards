import { CardBlock } from "../../app/core/models";

export function createBlock(
  overrides: Partial<CardBlock> = {}
): CardBlock {
  return {
    id: crypto.randomUUID(),
    cardId: '1',
    side: 'Front',
    type: 'Text',
    textValue: 'Default Text Value',
    imageId: null,
    ...overrides,
  };
}