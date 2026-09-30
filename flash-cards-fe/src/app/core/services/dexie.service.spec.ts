import { TestBed } from '@angular/core/testing';
import { DexieService } from './dexie.service';
import Dexie from 'dexie';
import { firstValueFrom, take, toArray } from 'rxjs';
import { CardProgress } from '../../features/card-progress/models';
import { mockCard, mockDeck, mockDeck2 } from '../../../test/data';
import { FlashCard } from '../../features/cards/models';
import { createCard } from '../../../test/factories';

describe('DexieService', () => {
  let service: DexieService;

  beforeEach(async () => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(DexieService);
    await service.createDB();
  });

  afterEach(async () => {
    service.db?.close();
    await Dexie.delete('FlashCardsDB');
  });

  it('should create the database', () => {
    expect(service.db).toBeTruthy();
    expect(service.db?.name).toBe('FlashCardsDB');
  });

  it('should add and get an item', async () => {
    const card = {
      id: 'card-1',
      name: 'Test card',
      createdAt: new Date(),
      updatedAt: new Date(),
      deletedAt: null,
      version: 1,
    };

    await firstValueFrom(service.add('cards', card));

    const result = await firstValueFrom(service.get('cards', card.id));

    expect(result).toEqual(card);
  });

  it('should update an item', async () => {
    const card = {
      id: 'card-1',
      name: 'Old name',
      createdAt: new Date(),
      updatedAt: new Date(),
      deletedAt: null,
      version: 1,
    };

    await firstValueFrom(service.put('cards', card));

    const updated = {
      ...card,
      name: 'New name',
    };

    await firstValueFrom(service.put('cards', updated));

    const result = await firstValueFrom(service.get('cards', updated.id));

    expect(result?.name).toBe('New name');
  });

  it('should delete an item', async () => {
    const card = {
      id: 'card-1',
      name: 'Test card',
      createdAt: new Date(),
      updatedAt: new Date(),
      deletedAt: null,
      version: 1,
    };

    await firstValueFrom(service.add('cards', card));
    await firstValueFrom(service.delete('cards', card.id));

    const result = await firstValueFrom(service.get('cards', card.id));

    expect(result).toBeUndefined();
  });

  it('should bulk add and bulk get items', async () => {
    const cards = [
      {
        id: 'card-1',
        name: 'One',
        createdAt: new Date(),
        updatedAt: new Date(),
        deletedAt: null,
        version: 1,
      },
      {
        id: 'card-2',
        name: 'Two',
        createdAt: new Date(),
        updatedAt: new Date(),
        deletedAt: null,
        version: 1,
      },
    ];

    await firstValueFrom(service.bulkAdd('cards', cards));

    const result = await firstValueFrom(service.bulkGet('cards', ['card-1', 'card-2']));

    expect(result).toEqual(cards);
  });

  it('should get progress based on id', async () => {
    const progress: CardProgress = {
      id: 'id-1',
      cardId: 'card-1',
      deckId: 'deck-1',
      deckListId: 'deckList-1',
      lastReviewed: null,
      nextReview: new Date(),
      interval: 5,
      intervalUnit: 'Minutes',
      reviewCount: 0,
      version: 1,
    };

    await firstValueFrom(service.add('progress', progress));

    const result = await firstValueFrom(service.get('progress', progress.id));

    expect(result).toEqual(progress);
  });

  it('should get a table as an array', async () => {
    const now = new Date('2026-01-01T00:00:00Z');

    const cards = [
      { id: 'card-1', name: 'One', createdAt: now, updatedAt: now, deletedAt: null, version: 1 },
      { id: 'card-2', name: 'Two', createdAt: now, updatedAt: now, deletedAt: null, version: 1 },
      { id: 'card-3', name: 'Three', createdAt: now, updatedAt: now, deletedAt: null, version: 1 },
    ];

    await firstValueFrom(service.bulkAdd('cards', cards));

    const result = await firstValueFrom(service.getAll('cards'));

    expect(result).toHaveLength(3);
    expect(result).toEqual(expect.arrayContaining(cards));
  });

  it('should throw if db is not initialized', () => {
    const uninitialized = new DexieService();

    expect(() => uninitialized.get('cards', 'card-1')).toThrow('DB not initialized.');
  });

  describe('transaction', () => {
    it('should put an item in a transaction', async () => {
      await firstValueFrom(
        service.transaction(['deck'], async (tx) => {
          await tx.put('deck', mockDeck);
        }),
      );

      const result = await firstValueFrom(service.getAll('deck'));

      expect(result).toEqual([mockDeck]);
    });

    it('should bulkPut items in a transaction', async () => {
      const decks = [mockDeck, mockDeck2];

      await firstValueFrom(
        service.transaction(['deck'], async (tx) => {
          await tx.bulkPut('deck', decks);
        }),
      );

      const result = await firstValueFrom(service.getAll('deck'));

      expect(result).toEqual(expect.arrayContaining(decks));
    });

    it('should bulkAdd items in a transaction', async () => {
      const decks = [mockDeck, mockDeck2];

      await firstValueFrom(
        service.transaction(['deck'], async (tx) => {
          await tx.bulkAdd('deck', decks);
        }),
      );

      const result = await firstValueFrom(service.getAll('deck'));

      expect(result).toEqual(expect.arrayContaining(decks));
    });

    it('should delete an item in a transaction', async () => {
      await firstValueFrom(service.put('deck', mockDeck));

      await firstValueFrom(
        service.transaction(['deck'], async (tx) => {
          await tx.delete('deck', mockDeck.id);
        }),
      );

      const result = await firstValueFrom(service.getAll('deck'));

      expect(result).toEqual([]);
    });

    it('should bulkDelete items in a transaction', async () => {
      await firstValueFrom(service.bulkPut('deck', [mockDeck, mockDeck2]));

      await firstValueFrom(
        service.transaction(['deck'], async (tx) => {
          await tx.bulkDelete('deck', [mockDeck.id, mockDeck2.id]);
        }),
      );

      const result = await firstValueFrom(service.getAll('deck'));

      expect(result).toEqual([]);
    });

    it('should clear a store in a transaction', async () => {
      await firstValueFrom(service.bulkPut('deck', [mockDeck, mockDeck2]));

      await firstValueFrom(
        service.transaction(['deck'], async (tx) => {
          await tx.clear('deck');
        }),
      );

      const result = await firstValueFrom(service.getAll('deck'));

      expect(result).toEqual([]);
    });

    it('should return the value returned by the transaction operation', async () => {
      const result = await firstValueFrom(
        service.transaction(['deck'], async () => {
          return 'success';
        }),
      );

      expect(result).toBe('success');
    });

    it('should support multiple stores in one transaction', async () => {
      await firstValueFrom(
        service.transaction(['deck', 'cards'], async (tx) => {
          await tx.put('deck', mockDeck);
          await tx.put('cards', mockCard);
        }),
      );

      const decks = await firstValueFrom(service.getAll('deck'));
      const cards = await firstValueFrom(service.getAll('cards'));

      expect(decks).toContainEqual(mockDeck);
      expect(cards).toContainEqual(mockCard);
    });

    it('should roll back all changes when the transaction fails', async () => {
      await expect(
        firstValueFrom(
          service.transaction(['deck', 'cards'], async (tx) => {
            await tx.put('deck', mockDeck);
            await tx.put('cards', mockCard);

            throw new Error('Transaction failed');
          }),
        ),
      ).rejects.toThrow('Transaction failed');

      const decks = await firstValueFrom(service.getAll('deck'));
      const cards = await firstValueFrom(service.getAll('cards'));

      expect(decks).toEqual([]);
      expect(cards).toEqual([]);
    });
  });

  describe('watchAll', () => {
    it('should throw when db is not initialized', () => {
      service['db'] = undefined;

      expect(() => service.watchAll<FlashCard, 'cards'>('cards')).toThrow('DB not initialized.');
    });

    it('should emit all items from the store', async () => {
      const cards = [
        createCard({ id: crypto.randomUUID() }),
        createCard({ id: crypto.randomUUID() }),
      ];

      await service['db']!.table('cards').bulkAdd(cards);

      const result = await firstValueFrom(
        service.watchAll<FlashCard, 'cards'>('cards').pipe(take(1)),
      );

      expect(result).toHaveLength(cards.length);
      expect(result).toEqual(expect.arrayContaining(cards));
    });

    it('should emit again when the store changes', async () => {
      const card = createCard({
        id: crypto.randomUUID(),
      });

      const emissions: FlashCard[][] = [];

      const subscription = service
        .watchAll<FlashCard, 'cards'>('cards')
        .subscribe((value) => emissions.push(value));

      try {
        await vi.waitFor(() => {
          expect(emissions).toEqual([[]]);
        });

        await service['db']!.table('cards').add(card);

        await vi.waitFor(() => {
          expect(emissions).toHaveLength(2);
        });

        expect(emissions[1]).toEqual([card]);
      } finally {
        subscription.unsubscribe();
      }
    });
  });
});
