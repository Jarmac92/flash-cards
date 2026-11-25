import { TestBed } from '@angular/core/testing';

import { LocalStateService } from './local-state.service';
import { createMockDbService } from '../../../test/mocks';
import { of, firstValueFrom, BehaviorSubject } from 'rxjs';
import {
  createBlock,
  createCard,
  createDeck,
  createDeckCard,
  createDeckChild,
} from '../../../test/factories';
import { createProgress } from '../../../test/factories/card-progress.factory';
import { DbService } from './db.service';
import { CardProgress, DeckContext } from '../../features/card-progress/models';
import { FlashCard, CardBlock } from '../../features/cards/models';
import { DeckCard } from '../../features/deck-cards/models';
import { DeckChild } from '../../features/deck-children/models';
import { Deck } from '../../features/decks/models';

describe('LocalState', () => {
  let service: LocalStateService;
  let db: ReturnType<typeof createMockDbService>;

  let cardStatesSubject: BehaviorSubject<[FlashCard[], CardBlock[]]>;
  let decksSubject: BehaviorSubject<Deck[]>;
  let deckCardsSubject: BehaviorSubject<DeckCard[]>;
  let deckChildrenSubject: BehaviorSubject<DeckChild[]>;
  let progressSubject: BehaviorSubject<CardProgress[]>;

  const mockCard = createCard({ id: 'card-1' });
  const mockBlock = createBlock({ cardId: mockCard.id });
  const mockDeck = createDeck({ id: 'deck-1' });
  const mockProgress = createProgress({ deckId: mockDeck.id, deckListId: DeckContext.DeckOnly });
  const mockDeckCard = createDeckCard({ cardId: mockCard.id, deckId: mockDeck.id });
  const mockDeckChild = createDeckChild({ parentDeckId: mockDeck.id });

  beforeEach(() => {
    db = createMockDbService();

    cardStatesSubject = new BehaviorSubject<[FlashCard[], CardBlock[]]>([[], []]);
    decksSubject = new BehaviorSubject<Deck[]>([]);
    deckCardsSubject = new BehaviorSubject<DeckCard[]>([]);
    deckChildrenSubject = new BehaviorSubject<DeckChild[]>([]);
    progressSubject = new BehaviorSubject<CardProgress[]>([]);

    db.watchAllCombined.mockReturnValue(cardStatesSubject.asObservable());

    db.watchAll.mockImplementation((storeName: string) => {
      switch (storeName) {
        case 'decks':
          return decksSubject.asObservable();

        case 'deckCards':
          return deckCardsSubject.asObservable();

        case 'deckChildren':
          return deckChildrenSubject.asObservable();

        case 'progress':
          return progressSubject.asObservable();

        default:
          throw new Error(`Unexpected store: ${storeName}`);
      }
    });

    TestBed.configureTestingModule({
      providers: [{ provide: DbService, useValue: db }],
    });
    service = TestBed.inject(LocalStateService);
  });

  async function initializeState({
    cards = [],
    blocks = [],
    decks = [],
    deckCards = [],
    deckChildren = [],
    progress = [],
  }: {
    cards?: FlashCard[];
    blocks?: CardBlock[];
    decks?: Deck[];
    deckCards?: DeckCard[];
    deckChildren?: DeckChild[];
    progress?: CardProgress[];
  } = {}): Promise<void> {
    cardStatesSubject.next([cards, blocks]);
    decksSubject.next(decks);
    deckCardsSubject.next(deckCards);
    deckChildrenSubject.next(deckChildren);
    progressSubject.next(progress);

    await firstValueFrom(service.initialize());
  }

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  describe('initialize', () => {
    it('initializes all local state', async () => {
      await initializeState({
        cards: [mockCard],
        blocks: [mockBlock],
        decks: [mockDeck],
        deckCards: [mockDeckCard],
        deckChildren: [mockDeckChild],
        progress: [mockProgress],
      });

      expect(service.getCard('card-1')).toEqual(mockCard);
      expect(service.getBlocks('card-1')).toEqual([mockBlock]);
      expect(service.getDeck('deck-1')).toEqual(mockDeck);
      expect(service.getDeckProgress('deck-1')).toEqual([mockProgress]);
      expect(service.getDeckCardsByCard('card-1')).toEqual([mockDeckCard]);
      expect(service.getDeckCardsByDeck('deck-1')).toEqual([mockDeckCard]);
      expect(service.getDeckChildrenByParent('deck-1')).toEqual([mockDeckChild]);

      expect(db.watchAllCombined).toHaveBeenCalledWith('cards', 'blocks');
      expect(db.watchAll).toHaveBeenCalledWith('decks');
      expect(db.watchAll).toHaveBeenCalledWith('progress');
      expect(db.watchAll).toHaveBeenCalledWith('deckCards');
      expect(db.watchAll).toHaveBeenCalledWith('deckChildren');
    });
  });

  describe('observable state', () => {
    beforeEach(async () => {
      await initializeState();
    });

    it('updates cards and blocks when the watched state changes', () => {
      cardStatesSubject.next([[mockCard], [mockBlock]]);

      expect(service.getCard('card-1')).toEqual(mockCard);
      expect(service.getBlocks('card-1')).toEqual([mockBlock]);
    });

    it('updates decks when the watched state changes', () => {
      decksSubject.next([mockDeck]);

      expect(service.getDeck('deck-1')).toEqual(mockDeck);
    });

    it('updates progress when the watched state changes', () => {
      progressSubject.next([mockProgress]);

      expect(service.getDeckProgress('deck-1')).toEqual([mockProgress]);
    });

    it('updates deck cards when the watched state changes', () => {
      deckCardsSubject.next([mockDeckCard]);

      expect(service.getDeckCardsByCard('card-1')).toEqual([mockDeckCard]);
      expect(service.getDeckCardsByDeck('deck-1')).toEqual([mockDeckCard]);
    });

    it('updates deck children when the watched state changes', () => {
      deckChildrenSubject.next([mockDeckChild]);

      expect(service.getDeckChildrenByParent('deck-1')).toEqual([mockDeckChild]);
    });
  });

  describe('progress defaults', () => {
    it('uses DeckOnly when deck list id is omitted', async () => {
      const deckListProgress = createProgress({
        id: 'progress-2',
        deckId: 'deck-1',
        deckListId: 'list-1',
      });

      await initializeState({
        progress: [mockProgress, deckListProgress],
      });

      expect(service.getDeckProgress('deck-1')).toEqual([mockProgress]);
    });
  });

  describe('sequence', () => {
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
      await initializeState({
        cards: [mockCard],
      });

      expect(service.getCard('card-1')).toEqual(mockCard);
    });

    it('returns undefined when the card does not exist', async () => {
      await initializeState();

      expect(service.getCard('missing')).toBeUndefined();
    });

    it('returns the card name', async () => {
      await initializeState({
        cards: [mockCard],
      });

      expect(service.getCardName('card-1')).toBe(mockCard.name);
    });

    it('returns Unknown Card when the card does not exist', async () => {
      await initializeState();

      expect(service.getCardName('missing')).toBe('Unknown Card');
    });

    it('returns true when the card is deleted', async () => {
      const card = createCard({
        id: 'card-1',
        name: 'Card One',
        deletedAt: new Date(),
      });

      await initializeState({
        cards: [card],
      });

      expect(service.cardDeleted('card-1')).toBe(true);
    });

    it('returns false when the card is not deleted', async () => {
      await initializeState({
        cards: [mockCard],
      });

      expect(service.cardDeleted('card-1')).toBe(false);
    });

    it('returns false when checking a missing card for deletion', async () => {
      await initializeState();

      expect(service.cardDeleted('missing')).toBe(false);
    });

    it('returns deck names assigned to card', async () => {
      await initializeState({
        cards: [mockCard],
        deckCards: [mockDeckCard],
        decks: [mockDeck]
      });

      expect(service.decksAssignedToCard('card-1')).toEqual([mockDeck.name]);
    });

    it('returns an empty array when no decks assigned to card', async () => {
      await initializeState();

      expect(service.decksAssignedToCard('card-1')).toEqual([]);
    });
  });

  describe('blocks', () => {
    it('groups blocks by card and returns them', async () => {
      const block1 = createBlock({ cardId: 'card-1' });
      const block2 = createBlock({ cardId: 'card-1' });
      const block3 = createBlock({ cardId: 'card-2' });

      await initializeState({
        blocks: [block1, block2, block3],
      });

      expect(service.getBlocks('card-1')).toEqual([block1, block2]);
      expect(service.getBlocks('card-2')).toEqual([block3]);
    });

    it('returns an empty array when the card has no blocks', async () => {
      await initializeState();

      expect(service.getBlocks('card-1')).toEqual([]);
    });
  });

  describe('decks', () => {
    it('returns a deck by id', async () => {
      await initializeState({
        decks: [mockDeck],
      });

      expect(service.getDeck('deck-1')).toEqual(mockDeck);
    });

    it('returns undefined when the deck does not exist', async () => {
      expect(service.getDeck('missing')).toBeUndefined();
    });

    it('returns true when the deck is deleted', async () => {
      const deck = createDeck({ id: 'deck-1', name: 'Deck One', deletedAt: new Date() });

      await initializeState({
        decks: [deck],
      });

      expect(service.deckDeleted('deck-1')).toBe(true);
    });

    it('returns false when the deck is not deleted', async () => {
      await initializeState({
        decks: [mockDeck],
      });

      expect(service.deckDeleted('deck-1')).toBe(false);
    });

    it('returns false when checking a missing deck for deletion', async () => {
      expect(service.deckDeleted('missing')).toBe(false);
    });
  });

  describe('deck cards', () => {
    it('groups deck cards by card and deck', async () => {
      const deckCard1 = createDeckCard({
        cardId: 'card-1',
        deckId: 'deck-1',
      });

      const deckCard2 = createDeckCard({
        cardId: 'card-1',
        deckId: 'deck-2',
      });

      const deckCard3 = createDeckCard({
        cardId: 'card-2',
        deckId: 'deck-1',
      });

      await initializeState({
        deckCards: [deckCard1, deckCard2, deckCard3],
      });

      expect(service.getDeckCardsByCard('card-1')).toEqual([deckCard1, deckCard2]);

      expect(service.getDeckCardsByCard('card-2')).toEqual([deckCard3]);

      expect(service.getDeckCardsByDeck('deck-1')).toEqual([deckCard1, deckCard3]);

      expect(service.getDeckCardsByDeck('deck-2')).toEqual([deckCard2]);
    });

    it('returns empty arrays when no deck cards exist', async () => {
      await initializeState();

      expect(service.getDeckCardsByCard('card-1')).toEqual([]);
      expect(service.getDeckCardsByDeck('deck-1')).toEqual([]);
    });
  });

  describe('deck children', () => {
    it('groups deck children by parent and child deck id', async () => {
      const child1 = createDeckChild({
        parentDeckId: 'deck-1',
        childDeckId: 'deck-2',
      });

      const child2 = createDeckChild({
        parentDeckId: 'deck-1',
        childDeckId: 'deck-3',
      });

      const child3 = createDeckChild({
        parentDeckId: 'deck-2',
        childDeckId: 'deck-4',
      });

      await initializeState({
        deckChildren: [child1, child2, child3],
      });

      expect(service.getDeckChildrenByParent('deck-1')).toEqual([child1, child2]);

      expect(service.getDeckChildrenByParent('deck-2')).toEqual([child3]);
    });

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

      await initializeState({
        deckChildren: [asParent, asChild, unrelated],
      });

      expect(service.getDeckChildren('deck-1')).toEqual([asParent, asChild]);
    });

    it('returns an empty array when the deck has no relationships', async () => {
      const deckChild = createDeckChild({
        parentDeckId: 'deck-1',
        childDeckId: 'deck-2',
      });

      await initializeState({
        deckChildren: [deckChild],
      });

      expect(service.getDeckChildren('missing')).toEqual([]);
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

      await initializeState({
        progress: [progress1, progress2, progress3],
      });

      expect(service.getDeckProgress('deck-1', 'list-1')).toEqual([progress1, progress2]);

      expect(service.getDeckProgress('deck-1', 'list-2')).toEqual([progress3]);
    });

    it('returns undefined when there is no progress', async () => {
      await initializeState();

      expect(service.getDeckProgress('deck-1', 'list-1')).toBeUndefined();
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

  describe('setBackendVersion', () => {
    it('should store the backend version', async () => {
      const version = '0.1.0-alpha.1';

      await firstValueFrom(service.setBackendVersion(version));

      expect(db.put).toHaveBeenCalledWith('settings', {
        key: 'backend-version',
        value: version,
      });
    });
  });
});
