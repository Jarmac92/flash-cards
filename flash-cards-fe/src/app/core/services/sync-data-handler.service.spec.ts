import { TestBed } from '@angular/core/testing';

import { EntityRef, SyncDataHandlerService } from './sync-data-handler.service';
import {
  createMockDbService,
  createMockDeckStateService,
  createMockHttpService,
  createMockLocalStateService,
} from '../../../test/mocks';
import { DbService, DbTransaction } from './db.service';
import { defer, firstValueFrom, from, of } from 'rxjs';
import { LocalStateService } from './local-state.service';
import { HttpService } from './http.service';
import { DeckStateService } from './deck-state.service';
import {
  createBlock,
  createCard,
  createCardDto,
  createCardProgressSync,
  createCardRequest,
  createCardSync,
  createConflictRequest,
  createDeck,
  createDeckCard,
  createDeckChild,
  createDeckDto,
  createDeckRequest,
  createDeckSync,
  createReviewProgressRequest,
  createSyncChange,
} from '../../../test/factories';
import { FullSync } from '../models/responses/full-sync.model';
import { createProgress, createProgressDto } from '../../../test/factories/card-progress.factory';
import { FlashCardMapper } from '../../features/cards/models';
import { DeckMapper } from '../../features/decks/models';
import { CardProgressMapper } from '../../features/card-progress/models';
import { ApplySyncs } from '../models';
import { PullCardsRequest } from '../../features/cards/api';

describe('SyncDataHandler', () => {
  let service: SyncDataHandlerService;
  let db: ReturnType<typeof createMockDbService>;
  let http: ReturnType<typeof createMockHttpService>;
  let localState: ReturnType<typeof createMockLocalStateService>;
  let deckState: ReturnType<typeof createMockDeckStateService>;

  let tx: {
    clear: ReturnType<typeof vi.fn>;
    bulkAdd: ReturnType<typeof vi.fn>;
    bulkPut: ReturnType<typeof vi.fn>;
    bulkDelete: ReturnType<typeof vi.fn>;
    put: ReturnType<typeof vi.fn>;
    delete: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    db = createMockDbService();
    http = createMockHttpService();
    localState = createMockLocalStateService();
    deckState = createMockDeckStateService();

    tx = {
      clear: vi.fn().mockResolvedValue(undefined),
      bulkAdd: vi.fn().mockResolvedValue(undefined),
      bulkPut: vi.fn().mockResolvedValue(undefined),
      bulkDelete: vi.fn().mockResolvedValue(undefined),
      put: vi.fn().mockResolvedValue(undefined),
      delete: vi.fn().mockResolvedValue(undefined),
    };

    db.transaction.mockImplementation((_stores, action) =>
      from(action(tx as unknown as DbTransaction)),
    );

    TestBed.configureTestingModule({
      providers: [
        SyncDataHandlerService,
        { provide: DbService, useValue: db },
        { provide: HttpService, useValue: http },
        { provide: LocalStateService, useValue: localState },
        { provide: DeckStateService, useValue: deckState },
      ],
    });

    service = TestBed.inject(SyncDataHandlerService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  describe('fullSync', () => {
    it('replaces local data in a transaction and refreshes local state', async () => {
      const cardDto = createCardDto({ id: 'card-1' });
      const block = createBlock({ id: 'block-1', cardId: 'card-1' });
      const deckDto = createDeckDto({ id: 'deck-1' });
      const deckCard = createDeckCard({
        deckId: 'deck-1',
        cardId: 'card-1',
      });
      const deckChild = createDeckChild({
        parentDeckId: 'deck-1',
        childDeckId: 'deck-2',
      });
      const progressDto = createProgressDto({
        id: 'progress-1',
        cardId: 'card-1',
        deckId: 'deck-1',
      });

      const response: FullSync = {
        cards: [cardDto],
        blocks: [block],
        decks: [deckDto],
        deckCards: [deckCard],
        deckChildren: [deckChild],
        cardProgresses: [progressDto],
        sequence: 42,
      };

      localState.refresh.mockReturnValue(of(undefined));

      await firstValueFrom(service.fullSync(response));

      expect(db.transaction).toHaveBeenCalledWith(
        ['cards', 'blocks', 'deck', 'deckCards', 'deckChildren', 'progress', 'settings'],
        expect.any(Function),
      );

      expect(tx.clear).toHaveBeenCalledTimes(6);
      expect(tx.clear).toHaveBeenCalledWith('cards');
      expect(tx.clear).toHaveBeenCalledWith('blocks');
      expect(tx.clear).toHaveBeenCalledWith('deck');
      expect(tx.clear).toHaveBeenCalledWith('deckCards');
      expect(tx.clear).toHaveBeenCalledWith('deckChildren');
      expect(tx.clear).toHaveBeenCalledWith('progress');

      expect(tx.bulkAdd).toHaveBeenCalledWith('cards', [FlashCardMapper.fromDto(cardDto)]);

      expect(tx.bulkAdd).toHaveBeenCalledWith('blocks', [block]);

      expect(tx.bulkAdd).toHaveBeenCalledWith('deck', [DeckMapper.fromDto(deckDto)]);

      expect(tx.bulkAdd).toHaveBeenCalledWith('deckCards', [deckCard]);
      expect(tx.bulkAdd).toHaveBeenCalledWith('deckChildren', [deckChild]);

      expect(tx.bulkAdd).toHaveBeenCalledWith('progress', [
        CardProgressMapper.fromDto(progressDto),
      ]);

      expect(tx.put).toHaveBeenCalledWith('settings', {
        key: 'sequence',
        value: 42,
      });

      expect(localState.refresh).toHaveBeenCalledOnce();
    });
  });

  describe('pullChanges', () => {
    it('fetches changed cards, decks and progress and keeps deletes', async () => {
      const cardChange = createSyncChange({
        entityId: 'card-1',
        operation: 'Update',
        entityType: 'FlashCard',
      });

      const deckChange = createSyncChange({
        entityId: 'deck-1',
        operation: 'Update',
        entityType: 'Deck',
      });

      const progressChange = createSyncChange({
        entityId: 'progress-1',
        operation: 'Update',
        entityType: 'CardProgress',
      });

      const deleteChange = createSyncChange({
        entityId: 'card-2',
        operation: 'Delete',
        entityType: 'FlashCard',
      });

      const cards = [createCardSync()];
      const decks = [createDeckSync()];
      const progress = [createProgressDto()];

      vi.spyOn(service, 'fetchCards').mockReturnValue(of(cards));
      vi.spyOn(service, 'fetchDecks').mockReturnValue(of(decks));
      vi.spyOn(service, 'fetchProgress').mockReturnValue(of(progress));

      const result = await firstValueFrom(
        service.pullChanges([cardChange, deckChange, progressChange, deleteChange]),
      );

      expect(service.fetchCards).toHaveBeenCalledWith({
        ids: ['card-1'],
        deckIds: [],
      });

      expect(service.fetchDecks).toHaveBeenCalledWith(['deck-1']);
      expect(service.fetchProgress).toHaveBeenCalledWith(['progress-1']);

      expect(result).toEqual({
        cards,
        decks,
        progress,
        deletes: [deleteChange],
      });
    });

    it('does not make pull requests when there are no matching changes', async () => {
      const deleteChange = createSyncChange({
        entityId: 'card-1',
        operation: 'Delete',
        entityType: 'FlashCard',
      });

      const fetchCards = vi.spyOn(service, 'fetchCards');
      const fetchDecks = vi.spyOn(service, 'fetchDecks');
      const fetchProgress = vi.spyOn(service, 'fetchProgress');

      const result = await firstValueFrom(service.pullChanges([deleteChange]));

      expect(fetchCards).not.toHaveBeenCalled();
      expect(fetchDecks).not.toHaveBeenCalled();
      expect(fetchProgress).not.toHaveBeenCalled();

      expect(result).toEqual({
        cards: [],
        decks: [],
        progress: [],
        deletes: [deleteChange],
      });
    });
  });

  describe('applyChanges', () => {
    it('applies sync data and updates the sequence in one transaction', async () => {
      const cardSync = createCardSync({
        card: createCardDto({ id: 'card-1' }),
        blocks: [
          createBlock({
            id: 'block-1',
            cardId: 'card-1',
          }),
        ],
        deckCards: [
          createDeckCard({
            deckId: 'deck-1',
            cardId: 'card-1',
          }),
        ],
      });

      const deckSync = createDeckSync({
        deck: createDeckDto({ id: 'deck-1' }),
        deckCards: [
          createDeckCard({
            deckId: 'deck-1',
            cardId: 'card-2',
          }),
        ],
        deckChildren: [
          createDeckChild({
            parentDeckId: 'deck-1',
            childDeckId: 'deck-2',
          }),
        ],
      });

      const progressDto = createProgressDto({
        id: 'progress-1',
      });

      const changes: ApplySyncs = {
        cards: [cardSync],
        decks: [deckSync],
        progress: [progressDto],
        deletes: [],
      };

      await firstValueFrom(service.applyChanges(changes, 50));

      expect(tx.bulkPut).toHaveBeenCalledWith('cards', [FlashCardMapper.fromDto(cardSync.card)]);

      expect(tx.bulkPut).toHaveBeenCalledWith('blocks', cardSync.blocks);

      expect(tx.bulkPut).toHaveBeenCalledWith('deck', [DeckMapper.fromDto(deckSync.deck)]);

      expect(tx.bulkPut).toHaveBeenCalledWith('deckCards', [
        ...cardSync.deckCards,
        ...deckSync.deckCards,
      ]);

      expect(tx.bulkPut).toHaveBeenCalledWith('deckChildren', deckSync.deckChildren);

      expect(tx.bulkPut).toHaveBeenCalledWith('progress', [
        CardProgressMapper.fromDto(progressDto),
      ]);

      expect(tx.put).toHaveBeenCalledWith('settings', {
        key: 'sequence',
        value: 50,
      });
    });

    it('handles deletes before putting changed entities', async () => {
      const deleteChange = createSyncChange({
        operation: 'Delete',
        entityType: 'CardProgress',
        entityId: 'progress-1',
      });

      const deleteRef: EntityRef = {
        entityType: 'CardProgress',
        id: deleteChange.entityId,
      };

      const handleDelete = vi.spyOn(service, 'handleDelete').mockResolvedValue(undefined);

      const changes: ApplySyncs = {
        cards: [],
        decks: [],
        progress: [],
        deletes: [deleteChange],
      };

      await firstValueFrom(service.applyChanges(changes, 10));

      expect(handleDelete).toHaveBeenCalledWith(tx, deleteRef);

      expect(tx.put).toHaveBeenCalledWith('settings', {
        key: 'sequence',
        value: 10,
      });
    });
  });

  describe('handleDelete', () => {
    it('deletes card progress', async () => {
      const target: EntityRef = {
        entityType: 'CardProgress',
        id: 'progress-1',
      };

      await service.handleDelete(tx as unknown as DbTransaction, target);

      expect(tx.delete).toHaveBeenCalledWith('progress', 'progress-1');

      expect(tx.bulkDelete).not.toHaveBeenCalled();
    });

    it('deletes a deck and its deck cards and deck children', async () => {
      const deckCards = [
        createDeckCard({
          deckId: 'deck-1',
          cardId: 'card-1',
        }),
        createDeckCard({
          deckId: 'deck-1',
          cardId: 'card-2',
        }),
      ];

      const deckChildren = [
        createDeckChild({
          parentDeckId: 'deck-1',
          childDeckId: 'deck-2',
        }),
      ];

      localState.getDeckCardsByDeck.mockReturnValue(deckCards);
      localState.getDeckChildren.mockReturnValue(deckChildren);

      const target: EntityRef = {
        entityType: 'Deck',
        id: 'deck-1',
      };

      await service.handleDelete(tx as unknown as DbTransaction, target);

      expect(localState.getDeckCardsByDeck).toHaveBeenCalledWith('deck-1');

      expect(localState.getDeckChildren).toHaveBeenCalledWith('deck-1');

      expect(tx.delete).toHaveBeenCalledWith('deck', 'deck-1');

      expect(tx.bulkDelete).toHaveBeenCalledWith('deckCards', [
        ['deck-1', 'card-1'],
        ['deck-1', 'card-2'],
      ]);

      expect(tx.bulkDelete).toHaveBeenCalledWith('deckChildren', [['deck-1', 'deck-2']]);
    });

    it('deletes a card and its deck cards and blocks', async () => {
      const deckCards = [
        createDeckCard({
          deckId: 'deck-1',
          cardId: 'card-1',
        }),
      ];

      const blocks = [
        createBlock({
          id: 'block-1',
          cardId: 'card-1',
        }),
        createBlock({
          id: 'block-2',
          cardId: 'card-1',
        }),
      ];

      localState.getDeckCardsByCard.mockReturnValue(deckCards);
      localState.getBlocks.mockReturnValue(blocks);

      const target: EntityRef = {
        entityType: 'FlashCard',
        id: 'card-1',
      };

      await service.handleDelete(tx as unknown as DbTransaction, target);

      expect(localState.getDeckCardsByCard).toHaveBeenCalledWith('card-1');

      expect(localState.getBlocks).toHaveBeenCalledWith('card-1');

      expect(tx.delete).toHaveBeenCalledWith('cards', 'card-1');

      expect(tx.bulkDelete).toHaveBeenCalledWith('deckCards', [['deck-1', 'card-1']]);

      expect(tx.bulkDelete).toHaveBeenCalledWith('blocks', ['block-1', 'block-2']);
    });
  });

  describe('fetch methods', () => {
    it('fetchDecks posts to deck/pull', async () => {
      const response = [createDeckSync()];

      http.post.mockReturnValue(of(response));

      const result = await firstValueFrom(service.fetchDecks(['deck-1']));

      expect(http.post).toHaveBeenCalledWith('deck/pull', {ids: ['deck-1']});

      expect(result).toEqual(response);
    });

    it('fetchCards posts to card/pull', async () => {
      const request: PullCardsRequest = {
        ids: ['card-1'],
        deckIds: ['deck-1'],
      };

      const response = [createCardSync()];

      http.post.mockReturnValue(of(response));

      const result = await firstValueFrom(service.fetchCards(request));

      expect(http.post).toHaveBeenCalledWith('card/pull', request);

      expect(result).toEqual(response);
    });

    it('fetchProgress posts to progress/pull', async () => {
      const response = [createProgressDto()];

      http.post.mockReturnValue(of(response));

      const result = await firstValueFrom(service.fetchProgress(['progress-1']));

      expect(http.post).toHaveBeenCalledWith('progress/pull', ['progress-1']);

      expect(result).toEqual(response);
    });
  });

  describe('handleRefresh', () => {
    it('routes deck syncs to refreshDecksFromSync', async () => {
      const sync1 = createDeckSync();
      const sync2 = createDeckSync();

      const spy = vi.spyOn(service, 'refreshDecksFromSync').mockReturnValue(of(undefined));

      await firstValueFrom(service.handleRefresh([sync1, sync2]));

      expect(spy).toHaveBeenCalledWith(sync1, sync2);
    });

    it('routes card syncs to refreshCardsFromSync', async () => {
      const sync = createCardSync();

      const spy = vi.spyOn(service, 'refreshCardsFromSync').mockReturnValue(of(undefined));

      await firstValueFrom(service.handleRefresh(sync));

      expect(spy).toHaveBeenCalledWith(sync);
    });

    it('routes progress syncs to refreshProgressFromSync', async () => {
      const sync = createCardProgressSync();

      const spy = vi.spyOn(service, 'refreshProgressFromSync').mockReturnValue(of(undefined));

      await firstValueFrom(service.handleRefresh(sync));

      expect(spy).toHaveBeenCalledWith(sync);
    });

    it('does nothing for mixed sync types', async () => {
      const deckSync = createDeckSync();
      const cardSync = createCardSync();

      const refreshDecks = vi.spyOn(service, 'refreshDecksFromSync');

      const refreshCards = vi.spyOn(service, 'refreshCardsFromSync');

      const refreshProgress = vi.spyOn(service, 'refreshProgressFromSync');

      await firstValueFrom(service.handleRefresh([deckSync, cardSync]));

      expect(refreshDecks).not.toHaveBeenCalled();
      expect(refreshCards).not.toHaveBeenCalled();
      expect(refreshProgress).not.toHaveBeenCalled();
    });
  });

  describe('refreshDecksFromSync', () => {
    it('updates decks, relationships, latest sequence and local state', async () => {
      const sync1 = createDeckSync({
        deck: createDeckDto({ id: 'deck-1' }),
        sequence: 10,
      });

      const sync2 = createDeckSync({
        deck: createDeckDto({ id: 'deck-2' }),
        sequence: 15,
      });

      deckState.replaceDeckCardsTx.mockResolvedValue(undefined);
      deckState.replaceDeckChildrenTx.mockResolvedValue(undefined);

      localState.refreshDecks.mockReturnValue(of(undefined));
      localState.refreshDeckCards.mockReturnValue(of(undefined));
      localState.refreshDeckChildren.mockReturnValue(of(undefined));

      await firstValueFrom(service.refreshDecksFromSync(sync1, sync2));

      expect(db.transaction).toHaveBeenCalledWith(
        ['deck', 'deckChildren', 'deckCards', 'settings'],
        expect.any(Function),
      );

      expect(tx.bulkPut).toHaveBeenCalledWith('deck', [
        DeckMapper.fromDto(sync1.deck),
        DeckMapper.fromDto(sync2.deck),
      ]);

      expect(deckState.replaceDeckCardsTx).toHaveBeenCalledWith(tx, sync1.deck.id, sync1.deckCards);

      expect(deckState.replaceDeckCardsTx).toHaveBeenCalledWith(tx, sync2.deck.id, sync2.deckCards);

      expect(deckState.replaceDeckChildrenTx).toHaveBeenCalledWith(
        tx,
        sync1.deck.id,
        sync1.deckChildren,
      );

      expect(deckState.replaceDeckChildrenTx).toHaveBeenCalledWith(
        tx,
        sync2.deck.id,
        sync2.deckChildren,
      );

      expect(tx.put).toHaveBeenCalledWith('settings', {
        key: 'sequence',
        value: 15,
      });

      expect(localState.refreshDecks).toHaveBeenCalledOnce();
      expect(localState.refreshDeckCards).toHaveBeenCalledOnce();
      expect(localState.refreshDeckChildren).toHaveBeenCalledOnce();
    });

    it('does not update sequence when no sync contains one', async () => {
      const sync = createDeckSync({
        sequence: undefined,
      });

      deckState.replaceDeckCardsTx.mockResolvedValue(undefined);
      deckState.replaceDeckChildrenTx.mockResolvedValue(undefined);

      localState.refreshDecks.mockReturnValue(of(undefined));
      localState.refreshDeckCards.mockReturnValue(of(undefined));
      localState.refreshDeckChildren.mockReturnValue(of(undefined));

      await firstValueFrom(service.refreshDecksFromSync(sync));

      expect(tx.put).not.toHaveBeenCalled();
    });
  });

  describe('refreshCardsFromSync', () => {
    it('updates cards, blocks, deck cards, latest sequence and local state', async () => {
      const sync1 = createCardSync({
        card: createCardDto({ id: 'card-1' }),
        sequence: 7,
      });

      const sync2 = createCardSync({
        card: createCardDto({ id: 'card-2' }),
        sequence: 12,
      });

      deckState.replaceDeckCardsTx.mockResolvedValue(undefined);

      localState.refreshCards.mockReturnValue(of(undefined));
      localState.refreshDeckCards.mockReturnValue(of(undefined));

      await firstValueFrom(service.refreshCardsFromSync(sync1, sync2));

      expect(db.transaction).toHaveBeenCalledWith(
        ['cards', 'blocks', 'deckCards', 'settings'],
        expect.any(Function),
      );

      expect(tx.bulkPut).toHaveBeenCalledWith('cards', [
        FlashCardMapper.fromDto(sync1.card),
        FlashCardMapper.fromDto(sync2.card),
      ]);

      expect(tx.bulkPut).toHaveBeenCalledWith('blocks', [...sync1.blocks, ...sync2.blocks]);

      expect(deckState.replaceCardDeckCardsTx).toHaveBeenCalledWith(
        tx,
        sync1.card.id,
        sync1.deckCards,
      );

      expect(deckState.replaceCardDeckCardsTx).toHaveBeenCalledWith(
        tx,
        sync2.card.id,
        sync2.deckCards,
      );

      expect(tx.put).toHaveBeenCalledWith('settings', {
        key: 'sequence',
        value: 12,
      });

      expect(localState.refreshCards).toHaveBeenCalledOnce();
      expect(localState.refreshDeckCards).toHaveBeenCalledOnce();
    });

    it('does not update sequence when no sync contains one', async () => {
      const sync = createCardSync({
        sequence: undefined,
      });

      deckState.replaceDeckCardsTx.mockResolvedValue(undefined);
      localState.refreshCards.mockReturnValue(of(undefined));
      localState.refreshDeckCards.mockReturnValue(of(undefined));

      await firstValueFrom(service.refreshCardsFromSync(sync));

      expect(tx.put).not.toHaveBeenCalled();
    });
  });

  describe('refreshProgressFromSync', () => {
    it('updates progress, latest sequence and refreshes local progress', async () => {
      const progress1 = createProgressDto({
        id: 'progress-1',
      });

      const progress2 = createProgressDto({
        id: 'progress-2',
      });

      const sync1 = createCardProgressSync({
        progresses: [progress1],
        sequence: 20,
      });

      const sync2 = createCardProgressSync({
        progresses: [progress2],
        sequence: 25,
      });

      localState.refreshProgress.mockReturnValue(of(undefined));

      await firstValueFrom(service.refreshProgressFromSync(sync1, sync2));

      expect(db.transaction).toHaveBeenCalledWith(['progress', 'settings'], expect.any(Function));

      expect(tx.bulkPut).toHaveBeenCalledWith('progress', [
        CardProgressMapper.fromDto(progress1),
        CardProgressMapper.fromDto(progress2),
      ]);

      expect(tx.put).toHaveBeenCalledWith('settings', {
        key: 'sequence',
        value: 25,
      });

      expect(localState.refreshProgress).toHaveBeenCalledOnce();
    });

    it('does not update sequence when no sync contains one', async () => {
      const sync = createCardProgressSync({
        sequence: undefined,
      });

      localState.refreshProgress.mockReturnValue(of(undefined));

      await firstValueFrom(service.refreshProgressFromSync(sync));

      expect(tx.put).not.toHaveBeenCalled();
    });
  });

  describe('handleConflict', () => {
    it('refreshes from the server value when the server entity still exists', async () => {
      const serverValue = createCardSync();

      const request = createConflictRequest({
        path: 'card/edit',
        error: {
          title: 'Conflict',
          status: 409,
          serverValue,
        },
      });

      const refreshSpy = vi.spyOn(service, 'handleRefresh').mockReturnValue(of(void 0));

      await firstValueFrom(service.handleConflict(request));

      expect(refreshSpy).toHaveBeenCalledWith(serverValue);
      expect(db.transaction).not.toHaveBeenCalled();
    });

    it('refreshes from multiple server values', async () => {
      const serverValue = [
        createCardSync({
          card: createCardDto({ id: 'card-1' }),
        }),
        createCardSync({
          card: createCardDto({ id: 'card-2' }),
        }),
      ];

      const request = createConflictRequest({
        path: 'card/delete',
        error: {
          title: 'Conflict',
          status: 409,
          serverValue,
        },
      });

      const refreshSpy = vi.spyOn(service, 'handleRefresh').mockReturnValue(of(void 0));

      await firstValueFrom(service.handleConflict(request));

      expect(refreshSpy).toHaveBeenCalledWith(serverValue);
      expect(db.transaction).not.toHaveBeenCalled();
    });

    it('deletes the local card when the server card was deleted', async () => {
      const request = createConflictRequest({
        path: 'card/edit',
        payload: createCardRequest({
          card: createCard({
            id: 'card-1',
          }),
        }),
        error: {
          title: 'Conflict',
          status: 409,
          serverValue: null,
        },
      });

      const handleDeleteSpy = vi.spyOn(service, 'handleDelete').mockResolvedValue();

      db.transaction.mockImplementation((_stores, callback) =>
        defer(() => callback(tx as unknown as DbTransaction)),
      );

      await firstValueFrom(service.handleConflict(request));

      expect(db.transaction).toHaveBeenCalledWith(
        ['cards', 'blocks', 'deck', 'deckCards', 'deckChildren', 'progress'],
        expect.any(Function),
      );

      expect(handleDeleteSpy).toHaveBeenCalledWith(tx, {
        entityType: 'FlashCard',
        id: 'card-1',
      });
    });

    it('deletes the local deck when the server deck was deleted', async () => {
      const request = createConflictRequest({
        path: 'deck/edit',
        payload: createDeckRequest({
          deck: createDeck({
            id: 'deck-1',
          }),
        }),
        error: {
          title: 'Conflict',
          status: 409,
          serverValue: null,
        },
      });

      const handleDeleteSpy = vi.spyOn(service, 'handleDelete').mockResolvedValue();

      db.transaction.mockImplementation((_stores, callback) =>
        defer(() => callback(tx as unknown as DbTransaction)),
      );

      await firstValueFrom(service.handleConflict(request));

      expect(handleDeleteSpy).toHaveBeenCalledWith(tx, {
        entityType: 'Deck',
        id: 'deck-1',
      });
    });

    it('deletes local progress when server progress was deleted', async () => {
      const request = createConflictRequest({
        path: 'progress/review',
        payload: createReviewProgressRequest({
          progress: createProgress({
            id: 'progress-1',
          }),
        }),
        error: {
          title: 'Conflict',
          status: 409,
          serverValue: null,
        },
      });

      const handleDeleteSpy = vi.spyOn(service, 'handleDelete').mockResolvedValue();

      db.transaction.mockImplementation((_stores, callback) =>
        defer(() => callback(tx as unknown as DbTransaction)),
      );

      await firstValueFrom(service.handleConflict(request));

      expect(handleDeleteSpy).toHaveBeenCalledWith(tx, {
        entityType: 'CardProgress',
        id: 'progress-1',
      });
    });

    it('throws when a delete target cannot be determined', () => {
      const request = createConflictRequest({
        path: 'unknown/path',
        error: {
          title: 'Conflict',
          status: 409,
          serverValue: null,
        },
      });

      expect(() => service.handleConflict(request)).toThrow(
        'Cannot determine delete target for unknown/path',
      );
    });
  });

  describe('buildConflictDisplay', () => {
    describe('card/edit', () => {
      it('shows the card as deleted when serverValue is null', () => {
        const request = createConflictRequest({
          path: 'card/edit',
          displayName: 'Card One',
          payload: createCardRequest({
            card: createCard({
              id: 'card-1',
              name: 'Card One',
            }),
            blocks: [],
          }),
          error: {
            title: 'Conflict',
            detail: 'This card was deleted on another device.',
            status: 409,
            serverValue: null,
          },
        });

        const result = service.buildConflictDisplay(request);

        expect(result).toEqual({
          message: 'This card was deleted on another device.',
          items: [
            {
              item: 'Card One',
              fields: [
                {
                  label: 'Name',
                  local: 'Card One',
                  server: 'Deleted',
                },
              ],
              changes: [],
            },
          ],
        });
      });

      it('falls back to the error title when detail is undefined', () => {
        const request = createConflictRequest({
          path: 'card/edit',
          payload: createCardRequest({
            card: createCard({
              name: 'Card One',
            }),
            blocks: [],
          }),
          error: {
            title: 'Card conflict',
            status: 409,
            serverValue: null,
          },
        });

        const result = service.buildConflictDisplay(request);

        expect(result.message).toBe('Card conflict');
      });

      it('shows a changed card name', () => {
        const request = createConflictRequest({
          path: 'card/edit',
          payload: createCardRequest({
            card: createCard({
              id: 'card-1',
              name: 'Local Name',
            }),
            blocks: [],
          }),
          error: {
            title: 'Conflict',
            status: 409,
            serverValue: createCardSync({
              card: createCardDto({
                id: 'card-1',
                name: 'Server Name',
              }),
              blocks: [],
            }),
          },
        });

        const result = service.buildConflictDisplay(request);

        expect(result.items).toEqual([
          {
            item: 'Local Name',
            fields: [
              {
                label: 'Name',
                local: 'Local Name',
                server: 'Server Name',
              },
            ],
            changes: [],
          },
        ]);
      });

      it('does not show the name when it has not changed', () => {
        const request = createConflictRequest({
          path: 'card/edit',
          payload: createCardRequest({
            card: createCard({
              id: 'card-1',
              name: 'Same Name',
            }),
            blocks: [],
          }),
          error: {
            title: 'Conflict',
            status: 409,
            serverValue: createCardSync({
              card: createCardDto({
                id: 'card-1',
                name: 'Same Name',
              }),
              blocks: [],
            }),
          },
        });

        const result = service.buildConflictDisplay(request);

        expect(result.items[0].fields).toEqual([]);
      });

      it('shows changed text blocks', () => {
        const request = createConflictRequest({
          path: 'card/edit',
          payload: createCardRequest({
            card: createCard({
              id: 'card-1',
              name: 'Card One',
            }),
            blocks: [
              createBlock({
                id: 'front-1',
                cardId: 'card-1',
                side: 'Front',
                type: 'Text',
                textValue: 'Local front',
              }),
              createBlock({
                id: 'back-1',
                cardId: 'card-1',
                side: 'Back',
                type: 'Text',
                textValue: 'Local back',
              }),
            ],
          }),
          error: {
            title: 'Conflict',
            status: 409,
            serverValue: createCardSync({
              card: createCardDto({
                id: 'card-1',
                name: 'Card One',
              }),
              blocks: [
                createBlock({
                  id: 'front-1',
                  cardId: 'card-1',
                  side: 'Front',
                  type: 'Text',
                  textValue: 'Server front',
                }),
                createBlock({
                  id: 'back-1',
                  cardId: 'card-1',
                  side: 'Back',
                  type: 'Text',
                  textValue: 'Server back',
                }),
              ],
            }),
          },
        });

        const result = service.buildConflictDisplay(request);

        expect(result.items[0].fields).toEqual([
          {
            label: 'Front',
            local: 'Local front',
            server: 'Server front',
          },
          {
            label: 'Back',
            local: 'Local back',
            server: 'Server back',
          },
        ]);
      });

      it('shows a locally existing block as deleted on the server', () => {
        const request = createConflictRequest({
          path: 'card/edit',
          payload: createCardRequest({
            card: createCard({
              id: 'card-1',
              name: 'Card One',
            }),
            blocks: [
              createBlock({
                id: 'front-1',
                cardId: 'card-1',
                side: 'Front',
                type: 'Text',
                textValue: 'Local front',
              }),
            ],
          }),
          error: {
            title: 'Conflict',
            status: 409,
            serverValue: createCardSync({
              card: createCardDto({
                id: 'card-1',
                name: 'Card One',
              }),
              blocks: [],
            }),
          },
        });

        const result = service.buildConflictDisplay(request);

        expect(result.items[0].fields).toContainEqual({
          label: 'Front',
          local: 'Local front',
          server: 'Deleted',
        });
      });

      it('shows a server block as deleted locally', () => {
        const request = createConflictRequest({
          path: 'card/edit',
          payload: createCardRequest({
            card: createCard({
              id: 'card-1',
              name: 'Card One',
            }),
            blocks: [],
          }),
          error: {
            title: 'Conflict',
            status: 409,
            serverValue: createCardSync({
              card: createCardDto({
                id: 'card-1',
                name: 'Card One',
              }),
              blocks: [
                createBlock({
                  id: 'front-1',
                  cardId: 'card-1',
                  side: 'Front',
                  type: 'Text',
                  textValue: 'Server front',
                }),
              ],
            }),
          },
        });

        const result = service.buildConflictDisplay(request);

        expect(result.items[0].fields).toContainEqual({
          label: 'Front',
          local: 'Deleted',
          server: 'Server front',
        });
      });

      it('ignores non-text blocks', () => {
        const request = createConflictRequest({
          path: 'card/edit',
          payload: createCardRequest({
            card: createCard({
              id: 'card-1',
              name: 'Card One',
            }),
            blocks: [
              createBlock({
                id: 'image-1',
                cardId: 'card-1',
                side: 'Front',
                type: 'Image',
                textValue: null,
              }),
            ],
          }),
          error: {
            title: 'Conflict',
            status: 409,
            serverValue: createCardSync({
              card: createCardDto({
                id: 'card-1',
                name: 'Card One',
              }),
              blocks: [],
            }),
          },
        });

        const result = service.buildConflictDisplay(request);

        expect(result.items[0].fields).toEqual([]);
      });
    });

    describe('progress/review', () => {
      it('shows progress differences', () => {
        const localNextReview = new Date('2026-09-30T12:00:00Z');
        const serverNextReview = new Date('2026-10-01T12:00:00Z');

        const request = createConflictRequest({
          path: 'progress/review',
          displayName: 'Card One',
          payload: createReviewProgressRequest({
            progress: createProgress({
              nextReview: localNextReview,
              interval: 2,
              intervalUnit: 'Days',
              reviewCount: 4,
            }),
          }),
          error: {
            title: 'Conflict',
            status: 409,
            serverValue: createCardProgressSync({
              progresses: [
                createProgressDto({
                  nextReview: serverNextReview.toISOString(),
                  interval: 5,
                  intervalUnit: 'Days',
                  reviewCount: 7,
                }),
              ],
            }),
          },
        });

        const result = service.buildConflictDisplay(request);

        expect(result).toEqual({
          items: [
            {
              item: 'Card One',
              fields: [
                {
                  label: 'Next review',
                  local: localNextReview.toLocaleString(),
                  server: serverNextReview.toLocaleString(),
                },
                {
                  label: 'Interval',
                  local: '2 Days',
                  server: '5 Days',
                },
                {
                  label: 'Reviews',
                  local: '4',
                  server: '7',
                },
              ],
              changes: [],
            },
          ],
        });
      });
    });

    describe('deck/edit', () => {
      it('shows the deck as deleted when serverValue is null', () => {
        const request = createConflictRequest({
          path: 'deck/edit',
          payload: createDeckRequest({
            deck: createDeck({
              id: 'deck-1',
              name: 'Deck One',
            }),
          }),
          error: {
            title: 'Conflict',
            detail: 'Deck was deleted.',
            status: 409,
            serverValue: null,
          },
        });

        expect(service.buildConflictDisplay(request)).toEqual({
          message: 'Deck was deleted.',
          items: [
            {
              item: 'Deck One',
              fields: [
                {
                  label: 'Name',
                  local: 'Deck One',
                  server: 'Deleted',
                },
              ],
              changes: [],
            },
          ],
        });
      });

      it('shows deck name, card and child deck differences', () => {
        localState.getCardName.mockImplementation((id: string) => {
          switch (id) {
            case 'card-local':
              return 'Local Card';
            case 'card-server':
              return 'Server Card';
            default:
              return '';
          }
        });

        localState.getDeckName.mockImplementation((id: string) => {
          switch (id) {
            case 'child-local':
              return 'Local Child';
            case 'child-server':
              return 'Server Child';
            default:
              return '';
          }
        });

        const request = createConflictRequest({
          path: 'deck/edit',
          payload: createDeckRequest({
            deck: createDeck({
              id: 'deck-1',
              name: 'Local Deck',
            }),
            deckCards: [
              createDeckCard({
                deckId: 'deck-1',
                cardId: 'card-shared',
              }),
              createDeckCard({
                deckId: 'deck-1',
                cardId: 'card-local',
              }),
            ],
            deckChildren: [
              createDeckChild({
                parentDeckId: 'deck-1',
                childDeckId: 'child-shared',
              }),
              createDeckChild({
                parentDeckId: 'deck-1',
                childDeckId: 'child-local',
              }),
            ],
          }),
          error: {
            title: 'Conflict',
            status: 409,
            serverValue: createDeckSync({
              deck: createDeckDto({
                id: 'deck-1',
                name: 'Server Deck',
              }),
              deckCards: [
                createDeckCard({
                  deckId: 'deck-1',
                  cardId: 'card-shared',
                }),
                createDeckCard({
                  deckId: 'deck-1',
                  cardId: 'card-server',
                }),
              ],
              deckChildren: [
                createDeckChild({
                  parentDeckId: 'deck-1',
                  childDeckId: 'child-shared',
                }),
                createDeckChild({
                  parentDeckId: 'deck-1',
                  childDeckId: 'child-server',
                }),
              ],
            }),
          },
        });

        const result = service.buildConflictDisplay(request);

        expect(result).toEqual({
          items: [
            {
              item: 'Local Deck',
              fields: [
                {
                  label: 'Name',
                  local: 'Local Deck',
                  server: 'Server Deck',
                },
              ],
              changes: [
                {
                  label: 'Cards',
                  local: ['Local Card'],
                  server: ['Server Card'],
                },
                {
                  label: 'Child decks',
                  local: ['Local Child'],
                  server: ['Server Child'],
                },
              ],
            },
          ],
        });
      });

      it('omits card and child deck changes when both sides are identical', () => {
        const deckCards = [
          createDeckCard({
            deckId: 'deck-1',
            cardId: 'card-1',
          }),
        ];

        const deckChildren = [
          createDeckChild({
            parentDeckId: 'deck-1',
            childDeckId: 'deck-2',
          }),
        ];

        const request = createConflictRequest({
          path: 'deck/edit',
          payload: createDeckRequest({
            deck: createDeck({
              id: 'deck-1',
              name: 'Deck One',
            }),
            deckCards,
            deckChildren,
          }),
          error: {
            title: 'Conflict',
            status: 409,
            serverValue: createDeckSync({
              deck: createDeckDto({
                id: 'deck-1',
                name: 'Deck One',
              }),
              deckCards,
              deckChildren,
            }),
          },
        });

        const result = service.buildConflictDisplay(request);

        expect(result.items[0].changes).toEqual([]);
      });
    });

    describe('card/delete', () => {
      it('shows every server card that prevented deletion', () => {
        const request = createConflictRequest({
          path: 'card/delete',
          error: {
            title: 'Conflict',
            status: 409,
            serverValue: [
              createCardSync({
                card: createCardDto({
                  id: 'card-1',
                  name: 'Card One',
                }),
              }),
              createCardSync({
                card: createCardDto({
                  id: 'card-2',
                  name: 'Card Two',
                }),
              }),
            ],
          },
        });

        const result = service.buildConflictDisplay(request);

        expect(result.items).toEqual([
          {
            item: 'Card One',
            fields: [
              {
                label: 'Name',
                local: 'Deleted',
                server: 'Card One',
              },
            ],
            changes: [],
          },
          {
            item: 'Card Two',
            fields: [
              {
                label: 'Name',
                local: 'Deleted',
                server: 'Card Two',
              },
            ],
            changes: [],
          },
        ]);
      });
    });

    describe('deck/delete', () => {
      it('shows every server deck that prevented deletion', () => {
        const request = createConflictRequest({
          path: 'deck/delete',
          error: {
            title: 'Conflict',
            status: 409,
            serverValue: [
              createDeckSync({
                deck: createDeckDto({
                  id: 'deck-1',
                  name: 'Deck One',
                }),
              }),
              createDeckSync({
                deck: createDeckDto({
                  id: 'deck-2',
                  name: 'Deck Two',
                }),
              }),
            ],
          },
        });

        const result = service.buildConflictDisplay(request);

        expect(result.items).toEqual([
          {
            item: 'Deck One',
            fields: [
              {
                label: 'Name',
                local: 'Deleted',
                server: 'Deck One',
              },
            ],
            changes: [],
          },
          {
            item: 'Deck Two',
            fields: [
              {
                label: 'Name',
                local: 'Deleted',
                server: 'Deck Two',
              },
            ],
            changes: [],
          },
        ]);
      });
    });

    it('throws for an unsupported conflict type', () => {
      const request = createConflictRequest({
        path: 'unknown/path',
      });

      expect(() => service.buildConflictDisplay(request)).toThrow(
        'An error has occured while displaying conflict.',
      );
    });
  });
});
