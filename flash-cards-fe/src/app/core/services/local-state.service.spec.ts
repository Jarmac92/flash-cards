import { TestBed } from '@angular/core/testing';

import { LocalStateService } from './local-state.service';
import { createMockDbService } from '../../../test/mocks';
import { of, firstValueFrom } from 'rxjs';
import {
  createBlock,
  createCard,
  createDeck,
  createDeckCard,
  createDeckChild,
} from '../../../test/factories';
import { createProgress } from '../../../test/factories/card-progress.factory';
import { DbService } from './db.service';
import { DeckContext } from '../../features/card-progress/models';

describe('LocalState', () => {
  let service: LocalStateService;
  let db: ReturnType<typeof createMockDbService>;

  beforeEach(() => {
    db = createMockDbService();

    TestBed.configureTestingModule({
      providers: [{ provide: DbService, useValue: db }],
    });
    service = TestBed.inject(LocalStateService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  describe('refresh', () => {
    it('refreshes all local state', async () => {
      const card = createCard({ id: 'card-1' });
      const block = createBlock({ cardId: 'card-1' });
      const deck = createDeck({ id: 'deck-1' });
      const deckCard = createDeckCard({
        cardId: 'card-1',
        deckId: 'deck-1',
      });
      const deckChild = createDeckChild({
        parentDeckId: 'deck-1',
        childDeckId: 'deck-2',
      });
      const progress = createProgress({
        cardId: 'card-1',
        deckId: 'deck-1',
        deckListId: DeckContext.DeckOnly,
      });

      db.getAll.mockImplementation((storeName: string) => {
        switch (storeName) {
          case 'cards':
            return of([card]);
          case 'blocks':
            return of([block]);
          case 'deck':
            return of([deck]);
          case 'progress':
            return of([progress]);
          case 'deckCards':
            return of([deckCard]);
          case 'deckChildren':
            return of([deckChild]);
          default:
            return of([]);
        }
      });

      await firstValueFrom(service.refresh());

      expect(service.getCard('card-1')).toEqual(card);
      expect(service.getBlocks('card-1')).toEqual([block]);
      expect(service.getDeck('deck-1')).toEqual(deck);
      expect(service.getDeckProgress('deck-1')).toEqual([progress]);
      expect(service.getDeckCardsByCard('card-1')).toEqual([deckCard]);
      expect(service.getDeckCardsByDeck('deck-1')).toEqual([deckCard]);
      expect(service.getDeckChildrenByParent('deck-1')).toEqual([deckChild]);

      expect(db.getAll).toHaveBeenCalledWith('cards');
      expect(db.getAll).toHaveBeenCalledWith('blocks');
      expect(db.getAll).toHaveBeenCalledWith('deck');
      expect(db.getAll).toHaveBeenCalledWith('progress');
      expect(db.getAll).toHaveBeenCalledWith('deckCards');
      expect(db.getAll).toHaveBeenCalledWith('deckChildren');
    });
  });

  describe('observable state', () => {
    it('updates cards and blocks when cards are refreshed', async () => {
      const card = createCard({ id: 'card-1' });
      const block = createBlock({ cardId: 'card-1' });

      db.getAll.mockImplementation((storeName: string) => {
        if (storeName === 'cards') return of([card]);
        if (storeName === 'blocks') return of([block]);
        return of([]);
      });

      await firstValueFrom(service.refreshCards());

      expect(await firstValueFrom(service.cards$)).toEqual([card]);
      expect(await firstValueFrom(service.blocks$)).toEqual([block]);
    });

    it('updates decks when decks are refreshed', async () => {
      const deck = createDeck({ id: 'deck-1' });

      db.getAll.mockReturnValue(of([deck]));

      await firstValueFrom(service.refreshDecks());

      expect(await firstValueFrom(service.decks$)).toEqual([deck]);
    });

    it('updates progress when progress is refreshed', async () => {
      const progress = createProgress({
        deckId: 'deck-1',
        deckListId: DeckContext.DeckOnly,
      });

      db.getAll.mockReturnValue(of([progress]));

      await firstValueFrom(service.refreshProgress());

      expect(await firstValueFrom(service.progress$)).toEqual([progress]);
    });

    it('updates deck cards when deck cards are refreshed', async () => {
      const deckCard = createDeckCard({
        deckId: 'deck-1',
        cardId: 'card-1',
      });

      db.getAll.mockReturnValue(of([deckCard]));

      await firstValueFrom(service.refreshDeckCards());

      expect(await firstValueFrom(service.deckCards$)).toEqual([deckCard]);
    });

    it('updates deck children when deck children are refreshed', async () => {
      const deckChild = createDeckChild({
        parentDeckId: 'deck-1',
        childDeckId: 'deck-2',
      });

      db.getAll.mockReturnValue(of([deckChild]));

      await firstValueFrom(service.refreshDeckChildren());

      expect(await firstValueFrom(service.deckChildren$)).toEqual([deckChild]);
    });
  });

  describe('progress defaults', () => {
    it('uses DeckOnly when deck list id is omitted', async () => {
      const deckOnlyProgress = createProgress({
        id: 'progress-1',
        deckId: 'deck-1',
        deckListId: DeckContext.DeckOnly,
      });
      const deckListProgress = createProgress({
        id: 'progress-2',
        deckId: 'deck-1',
        deckListId: 'list-1',
      });

      db.getAll.mockReturnValue(of([deckOnlyProgress, deckListProgress]));

      await firstValueFrom(service.refreshProgress());

      expect(service.getDeckProgress('deck-1')).toEqual([deckOnlyProgress]);
    });
  });

  describe('sequence', () => {
    it('sets the current sequence', async () => {
      db.put.mockReturnValue(of(undefined));

      await firstValueFrom(service.setCurrentSequence(42));

      expect(db.put).toHaveBeenCalledWith('settings', {
        key: 'sequence',
        value: 42,
      });
    });

    it('gets the current sequence', async () => {
      db.get.mockReturnValue(
        of({
          key: 'sequence',
          value: 42,
        }),
      );

      const result = await firstValueFrom(service.getCurrentSequence());

      expect(db.get).toHaveBeenCalledWith('settings', 'sequence');
      expect(result).toBe(42);
    });

    it('returns 0 when the current sequence does not exist', async () => {
      db.get.mockReturnValue(of(undefined));

      const result = await firstValueFrom(service.getCurrentSequence());

      expect(result).toBe(0);
    });
  });

  describe('cards', () => {
    it('returns a card by id', async () => {
      const card = createCard({ id: 'card-1', name: 'Card One' });

      db.getAll.mockReturnValue(of([card]));

      await firstValueFrom(service.refreshCards());

      expect(service.getCard('card-1')).toEqual(card);
    });

    it('returns undefined when the card does not exist', async () => {
      db.getAll.mockReturnValue(of([]));

      await firstValueFrom(service.refreshCards());

      expect(service.getCard('missing')).toBeUndefined();
    });

    it('returns the card name', async () => {
      const card = createCard({ id: 'card-1', name: 'Card One' });

      db.getAll.mockReturnValue(of([card]));

      await firstValueFrom(service.refreshCards());

      expect(service.getCardName('card-1')).toBe('Card One');
    });

    it('returns Unknown Card when the card does not exist', async () => {
      db.getAll.mockReturnValue(of([]));

      await firstValueFrom(service.refreshCards());

      expect(service.getCardName('missing')).toBe('Unknown Card');
    });

    it('returns true when the card is deleted', async () => {
      const card = createCard({ id: 'card-1', name: 'Card One', deletedAt: new Date() });

      db.getAll.mockReturnValue(of([card]));

      await firstValueFrom(service.refreshCards());

      expect(service.cardDeleted('card-1')).toBe(true);
    });

    it('returns false when the card is not deleted', async () => {
      const card = createCard({ id: 'card-1', name: 'Card One' });

      db.getAll.mockReturnValue(of([card]));

      await firstValueFrom(service.refreshCards());

      expect(service.cardDeleted('card-1')).toBe(false);
    });

    it('returns false when checking a missing card for deletion', async () => {
      db.getAll.mockReturnValue(of([]));

      await firstValueFrom(service.refreshCards());

      expect(service.cardDeleted('missing')).toBe(false);
    });
  });

  describe('blocks', () => {
    it('groups blocks by card and returns them', async () => {
      const block1 = createBlock({ cardId: 'card-1' });
      const block2 = createBlock({ cardId: 'card-1' });
      const block3 = createBlock({ cardId: 'card-2' });

      db.getAll.mockReturnValue(of([block1, block2, block3]));

      await firstValueFrom(service.refreshCards());

      expect(service.getBlocks('card-1')).toEqual([block1, block2]);

      expect(service.getBlocks('card-2')).toEqual([block3]);
    });

    it('returns an empty array when the card has no blocks', async () => {
      db.getAll.mockReturnValue(of([]));

      await firstValueFrom(service.refreshCards());

      expect(service.getBlocks('card-1')).toEqual([]);
    });
  });

  describe('decks', () => {
    it('returns a deck by id', async () => {
      const deck = createDeck({ id: 'deck-1', name: 'Deck One' });

      db.getAll.mockReturnValue(of([deck]));

      await firstValueFrom(service.refreshDecks());

      expect(service.getDeck('deck-1')).toEqual(deck);
    });

    it('returns undefined when the deck does not exist', async () => {
      db.getAll.mockReturnValue(of([]));

      await firstValueFrom(service.refreshDecks());

      expect(service.getDeck('missing')).toBeUndefined();
    });

    it('returns true when the deck is deleted', async () => {
      const deck = createDeck({ id: 'deck-1', name: 'Deck One', deletedAt: new Date() });

      db.getAll.mockReturnValue(of([deck]));

      await firstValueFrom(service.refreshDecks());

      expect(service.deckDeleted('deck-1')).toBe(true);
    });

    it('returns false when the deck is not deleted', async () => {
      const deck = createDeck({ id: 'deck-1', name: 'Deck One' });

      db.getAll.mockReturnValue(of([deck]));

      await firstValueFrom(service.refreshDecks());

      expect(service.deckDeleted('deck-1')).toBe(false);
    });

    it('returns false when checking a missing deck for deletion', async () => {
      db.getAll.mockReturnValue(of([]));

      await firstValueFrom(service.refreshDecks());

      expect(service.deckDeleted('missing')).toBe(false);
    });
  });

  describe('deck cards', () => {
    it('groups deck cards by card and deck', async () => {
      const deckCard1 = createDeckCard({ cardId: 'card-1', deckId: 'deck-1' });
      const deckCard2 = createDeckCard({ cardId: 'card-1', deckId: 'deck-2' });
      const deckCard3 = createDeckCard({ cardId: 'card-2', deckId: 'deck-1' });

      db.getAll.mockReturnValue(of([deckCard1, deckCard2, deckCard3]));

      await firstValueFrom(service.refreshDeckCards());

      expect(service.getDeckCardsByCard('card-1')).toEqual([deckCard1, deckCard2]);

      expect(service.getDeckCardsByCard('card-2')).toEqual([deckCard3]);

      expect(service.getDeckCardsByDeck('deck-1')).toEqual([deckCard1, deckCard3]);

      expect(service.getDeckCardsByDeck('deck-2')).toEqual([deckCard2]);
    });

    it('returns empty arrays when no deck cards exist', async () => {
      db.getAll.mockReturnValue(of([]));

      await firstValueFrom(service.refreshDeckCards());

      expect(service.getDeckCardsByCard('card-1')).toEqual([]);
      expect(service.getDeckCardsByDeck('deck-1')).toEqual([]);
    });
  });

  describe('deck children', () => {
    it('groups deck children by parent deck id', async () => {
      const child1 = createDeckChild({ parentDeckId: 'deck-1', childDeckId: 'deck-2' });
      const child2 = createDeckChild({ parentDeckId: 'deck-1', childDeckId: 'deck-3' });
      const child3 = createDeckChild({ parentDeckId: 'deck-2', childDeckId: 'deck-4' });

      db.getAll.mockReturnValue(of([child1, child2, child3]));

      await firstValueFrom(service.refreshDeckChildren());

      expect(service.getDeckChildrenByParent('deck-1')).toEqual([child1, child2]);

      expect(service.getDeckChildrenByParent('deck-2')).toEqual([child3]);
    });

    it('returns an empty array when the deck has no children', async () => {
      db.getAll.mockReturnValue(of([]));

      await firstValueFrom(service.refreshDeckChildren());

      expect(service.getDeckChildrenByParent('deck-1')).toEqual([]);
    });
  });

  describe('progress', () => {
    it('groups progress by deck and deck list', async () => {
      const progress1 = createProgress({
        id: 'progress-1',
        deckId: 'deck-1',
        deckListId: 'list-1',
      });
      const progress2 = createProgress({
        id: 'progress-2',
        deckId: 'deck-1',
        deckListId: 'list-1',
      });
      const progress3 = createProgress({
        id: 'progress-3',
        deckId: 'deck-1',
        deckListId: 'list-2',
      });

      db.getAll.mockReturnValue(of([progress1, progress2, progress3]));

      await firstValueFrom(service.refreshProgress());

      expect(service.getDeckProgress('deck-1', 'list-1')).toEqual([progress1, progress2]);

      expect(service.getDeckProgress('deck-1', 'list-2')).toEqual([progress3]);
    });

    it('returns undefined when there is no progress', async () => {
      db.getAll.mockReturnValue(of([]));

      await firstValueFrom(service.refreshProgress());

      expect(service.getDeckProgress('deck-1', 'list-1')).toBeUndefined();
    });
  });

  describe('deck children', () => {
    it('returns deck children where the deck is either parent or child', async () => {
      const asParent = createDeckChild({
        parentDeckId: 'deck-1',
        childDeckId: 'deck-2',
      });
      const asChild = createDeckChild({
        parentDeckId: 'deck-3',
        childDeckId: 'deck-1',
      });
      const unrelated = createDeckChild({
        parentDeckId: 'deck-4',
        childDeckId: 'deck-5',
      });

      db.getAll.mockReturnValue(of([asParent, asChild, unrelated]));

      await firstValueFrom(service.refreshDeckChildren());

      expect(service.getDeckChildren('deck-1')).toEqual([asParent, asChild]);
    });

    it('returns an empty array when the deck has no relationships', async () => {
      const deckChild = createDeckChild({
        parentDeckId: 'deck-1',
        childDeckId: 'deck-2',
      });

      db.getAll.mockReturnValue(of([deckChild]));

      await firstValueFrom(service.refreshDeckChildren());

      expect(service.getDeckChildren('missing')).toEqual([]);
    });
  });

  describe('gets last position', () => {
    it('returns -1 when the deck has no cards', () => {
      vi.spyOn(service, 'getDeckCardsByDeck').mockReturnValue([]);

      expect(service.getLastPosition('deck-1')).toBe(-1);
    });

    it('returns the highest position for the deck', () => {
      vi.spyOn(service, 'getDeckCardsByDeck').mockReturnValue([
        createDeckCard({ deckId: 'deck-1', cardId: 'card-1', position: 0 }),
        createDeckCard({ deckId: 'deck-1', cardId: 'card-2', position: 3 }),
        createDeckCard({ deckId: 'deck-1', cardId: 'card-3', position: 1 }),
      ]);

      expect(service.getLastPosition('deck-1')).toBe(3);
    });
  });
});
