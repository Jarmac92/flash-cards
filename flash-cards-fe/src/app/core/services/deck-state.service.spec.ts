import { TestBed } from '@angular/core/testing';

import { DeckStateService } from './deck-state.service';
import { createMockDbService, createMockLocalStateService } from '../../../test/mocks';
import { DbService, DbTransaction } from './db.service';
import { LocalStateService } from './local-state.service';
import { createDeckCard, createDeckChild } from '../../../test/factories';
import { from } from 'rxjs';

describe('DeckState', () => {
  let service: DeckStateService;
  let db: ReturnType<typeof createMockDbService>;
  let localState: ReturnType<typeof createMockLocalStateService>;

  beforeEach(() => {
    db = createMockDbService();
    localState = createMockLocalStateService();

    TestBed.configureTestingModule({
      providers: [
        { provide: DbService, useValue: db },
        { provide: LocalStateService, useValue: localState },
      ],
    });
    service = TestBed.inject(DeckStateService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  describe('replaceDeckCards', () => {
    it('should replace deck cards in a transaction', () => {
      const deckId = 'deck-1';
      const deckCards = [
        createDeckCard({ deckId, cardId: 'card-1' }),
        createDeckCard({ deckId, cardId: 'card-2' }),
      ];

      const tx = {
        bulkDelete: vi.fn(),
        bulkPut: vi.fn(),
      } as unknown as DbTransaction;

      db.transaction.mockImplementation((_stores, operation) => from(operation(tx)));

      vi.spyOn(service, 'replaceDeckCardsTx').mockResolvedValue();

      service.replaceDeckCards(deckId, deckCards).subscribe();

      expect(db.transaction).toHaveBeenCalledOnce();
      expect(db.transaction).toHaveBeenCalledWith(['deckCards'], expect.any(Function));

      expect(service.replaceDeckCardsTx).toHaveBeenCalledWith(tx, deckId, deckCards);
    });
  });

  describe('replaceDeckChildren', () => {
    it('should replace deck children in a transaction', () => {
      const deckId = 'deck-1';
      const deckChildren = [
        createDeckChild({
          parentDeckId: deckId,
          childDeckId: 'deck-2',
        }),
        createDeckChild({
          parentDeckId: deckId,
          childDeckId: 'deck-3',
        }),
      ];

      const tx = {
        bulkDelete: vi.fn(),
        bulkPut: vi.fn(),
      } as unknown as DbTransaction;

      db.transaction.mockImplementation((_stores, operation) => from(operation(tx)));

      vi.spyOn(service, 'replaceDeckChildrenTx').mockResolvedValue();

      service.replaceDeckChildren(deckId, deckChildren).subscribe();

      expect(db.transaction).toHaveBeenCalledOnce();
      expect(db.transaction).toHaveBeenCalledWith(['deckChildren'], expect.any(Function));

      expect(service.replaceDeckChildrenTx).toHaveBeenCalledWith(tx, deckId, deckChildren);
    });
  });

  describe('replaceDeckCardsTx', () => {
    it('should delete existing deck cards and put replacements', async () => {
      const deckId = 'deck-1';

      const currentDeckCards = [
        createDeckCard({ deckId, cardId: 'card-1' }),
        createDeckCard({ deckId, cardId: 'card-2' }),
      ];

      const newDeckCards = [
        createDeckCard({ deckId, cardId: 'card-3' }),
        createDeckCard({ deckId, cardId: 'card-4' }),
      ];

      localState.getDeckCardsByDeck.mockReturnValue(currentDeckCards);

      const tx = {
        bulkDelete: vi.fn().mockResolvedValue(undefined),
        bulkPut: vi.fn().mockResolvedValue(undefined),
      } as unknown as DbTransaction;

      await service.replaceDeckCardsTx(tx, deckId, newDeckCards);

      expect(localState.getDeckCardsByDeck).toHaveBeenCalledWith(deckId);

      expect(tx.bulkDelete).toHaveBeenCalledWith('deckCards', [
        ['deck-1', 'card-1'],
        ['deck-1', 'card-2'],
      ]);

      expect(tx.bulkPut).toHaveBeenCalledWith('deckCards', newDeckCards);
    });

    it('should put deck cards when there are no existing deck cards', async () => {
      const deckId = 'deck-1';
      const deckCards = [createDeckCard({ deckId, cardId: 'card-1' })];

      localState.getDeckCardsByDeck.mockReturnValue([]);

      const tx = {
        bulkDelete: vi.fn().mockResolvedValue(undefined),
        bulkPut: vi.fn().mockResolvedValue(undefined),
      } as unknown as DbTransaction;

      await service.replaceDeckCardsTx(tx, deckId, deckCards);

      expect(tx.bulkDelete).toHaveBeenCalledWith('deckCards', []);
      expect(tx.bulkPut).toHaveBeenCalledWith('deckCards', deckCards);
    });

    it('should not put deck cards when deleting existing cards fails', async () => {
      const deckId = 'deck-1';

      localState.getDeckCardsByDeck.mockReturnValue([createDeckCard({ deckId, cardId: 'card-1' })]);

      const tx = {
        bulkDelete: vi.fn().mockRejectedValue(new Error('Delete failed')),
        bulkPut: vi.fn().mockResolvedValue(undefined),
      } as unknown as DbTransaction;

      await expect(service.replaceDeckCardsTx(tx, deckId, [])).rejects.toThrow('Delete failed');

      expect(tx.bulkPut).not.toHaveBeenCalled();
    });
  });

  describe('replaceDeckChildrenTx', () => {
    it('should delete existing deck children and put replacements', async () => {
      const deckId = 'deck-1';

      const currentDeckChildren = [
        createDeckChild({
          parentDeckId: deckId,
          childDeckId: 'deck-2',
        }),
        createDeckChild({
          parentDeckId: deckId,
          childDeckId: 'deck-3',
        }),
      ];

      const newDeckChildren = [
        createDeckChild({
          parentDeckId: deckId,
          childDeckId: 'deck-4',
        }),
      ];

      localState.getDeckChildrenByParent.mockReturnValue(currentDeckChildren);

      const tx = {
        bulkDelete: vi.fn().mockResolvedValue(undefined),
        bulkPut: vi.fn().mockResolvedValue(undefined),
      } as unknown as DbTransaction;

      await service.replaceDeckChildrenTx(tx, deckId, newDeckChildren);

      expect(localState.getDeckChildrenByParent).toHaveBeenCalledWith(deckId);

      expect(tx.bulkDelete).toHaveBeenCalledWith('deckChildren', [
        ['deck-1', 'deck-2'],
        ['deck-1', 'deck-3'],
      ]);

      expect(tx.bulkPut).toHaveBeenCalledWith('deckChildren', newDeckChildren);
    });
  });
});
