import { TestBed } from '@angular/core/testing';
import { DexieService } from './dexie.service';
import Dexie from 'dexie';
import { firstValueFrom, take } from 'rxjs';
import { FlashCard } from '../../features/cards/models';
import { createCard, createDeck, createProgress } from '../../../test/factories';
import { Deck } from '../../features/decks/models';

describe('DexieService', () => {
  let service: DexieService;
  const mockCard = createCard();
  const mockCards = [mockCard, createCard()];
  const mockDeck = createDeck();
  const mockDeck2 = createDeck();
  const mockDecks = [mockDeck, mockDeck2];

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
    await firstValueFrom(service.add('cards', mockCard));

    const result = await firstValueFrom(service.get('cards', mockCard.id));

    expect(result).toEqual(mockCard);
  });

  it('should update an item', async () => {
    await firstValueFrom(service.put('cards', mockCard));

    const updated = {
      ...mockCard,
      name: 'New name',
    };

    await firstValueFrom(service.put('cards', updated));

    const result = await firstValueFrom(service.get('cards', updated.id));

    expect(result?.name).toBe('New name');
  });

  it('should delete an item', async () => {
    await firstValueFrom(service.add('cards', mockCard));
    await firstValueFrom(service.delete('cards', mockCard.id));

    const result = await firstValueFrom(service.get('cards', mockCard.id));

    expect(result).toBeUndefined();
  });

  it('should bulk add and bulk get items', async () => {
    const cards = [
      createCard({id: 'card-1'}),
      createCard({id: 'card-2'})
    ];

    await firstValueFrom(service.bulkAdd('cards', cards));

    const result = await firstValueFrom(service.bulkGet('cards', ['card-1', 'card-2']));

    expect(result).toEqual(cards);
  });

  it('should get progress based on id', async () => {
    const progress = createProgress();

    await firstValueFrom(service.add('progress', progress));

    const result = await firstValueFrom(service.get('progress', progress.id));

    expect(result).toEqual(progress);
  });

  it('should get a table as an array', async () => {
    const cards = [
      createCard(),
      createCard(),
      createCard()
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
        service.transaction(['decks'], async (tx) => {
          await tx.put('decks', mockDeck);
        }),
      );

      const result = await firstValueFrom(service.getAll('decks'));

      expect(result).toEqual([mockDeck]);
    });

    it('should bulkPut items in a transaction', async () => {
      await firstValueFrom(
        service.transaction(['decks'], async (tx) => {
          await tx.bulkPut('decks', mockDecks);
        }),
      );

      const result = await firstValueFrom(service.getAll('decks'));

      expect(result).toEqual(expect.arrayContaining(mockDecks));
    });

    it('should bulkAdd items in a transaction', async () => {
      await firstValueFrom(
        service.transaction(['decks'], async (tx) => {
          await tx.bulkAdd('decks', mockDecks);
        }),
      );

      const result = await firstValueFrom(service.getAll('decks'));

      expect(result).toEqual(expect.arrayContaining(mockDecks));
    });

    it('should delete an item in a transaction', async () => {
      await firstValueFrom(service.put('decks', mockDeck));

      await firstValueFrom(
        service.transaction(['decks'], async (tx) => {
          await tx.delete('decks', mockDeck.id);
        }),
      );

      const result = await firstValueFrom(service.getAll('decks'));

      expect(result).toEqual([]);
    });

    it('should bulkDelete items in a transaction', async () => {
      await firstValueFrom(service.bulkPut('decks', mockDecks));

      await firstValueFrom(
        service.transaction(['decks'], async (tx) => {
          await tx.bulkDelete('decks', [mockDeck.id, mockDeck2.id]);
        }),
      );

      const result = await firstValueFrom(service.getAll('decks'));

      expect(result).toEqual([]);
    });

    it('should clear a store in a transaction', async () => {
      await firstValueFrom(service.bulkPut('decks', mockDecks));

      await firstValueFrom(
        service.transaction(['decks'], async (tx) => {
          await tx.clear('decks');
        }),
      );

      const result = await firstValueFrom(service.getAll('decks'));

      expect(result).toEqual([]);
    });

    it('should return the value returned by the transaction operation', async () => {
      const result = await firstValueFrom(
        service.transaction(['decks'], async () => {
          return 'success';
        }),
      );

      expect(result).toBe('success');
    });

    it('should support multiple stores in one transaction', async () => {
      await firstValueFrom(
        service.transaction(['decks', 'cards'], async (tx) => {
          await tx.put('decks', mockDeck);
          await tx.put('cards', mockCard);
        }),
      );

      const decks = await firstValueFrom(service.getAll('decks'));
      const cards = await firstValueFrom(service.getAll('cards'));

      expect(decks).toContainEqual(mockDeck);
      expect(cards).toContainEqual(mockCard);
    });

    it('should roll back all changes when the transaction fails', async () => {
      await expect(
        firstValueFrom(
          service.transaction(['decks', 'cards'], async (tx) => {
            await tx.put('decks', mockDeck);
            await tx.put('cards', mockCard);

            throw new Error('Transaction failed');
          }),
        ),
      ).rejects.toThrow('Transaction failed');

      const decks = await firstValueFrom(service.getAll('decks'));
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
      await service['db']!.table('cards').bulkAdd(mockCards);

      const result = await firstValueFrom(
        service.watchAll<FlashCard, 'cards'>('cards').pipe(take(1)),
      );

      expect(result).toHaveLength(mockCards.length);
      expect(result).toEqual(expect.arrayContaining(mockCards));
    });

    it('should emit again when the store changes', async () => {
      const emissions: FlashCard[][] = [];

      const subscription = service
        .watchAll<FlashCard, 'cards'>('cards')
        .subscribe((value) => emissions.push(value));

      try {
        await vi.waitFor(() => {
          expect(emissions).toEqual([[]]);
        });

        await service['db']!.table('cards').add(mockCard);

        await vi.waitFor(() => {
          expect(emissions).toHaveLength(2);
        });

        expect(emissions[1]).toEqual([mockCard]);
      } finally {
        subscription.unsubscribe();
      }
    });
  });

  describe('watchAllCombined', () => {
    it('should throw when db is not initialized', () => {
      service['db'] = undefined;

      expect(() =>
        service.watchAllCombined<FlashCard, Deck, 'cards', 'decks'>('cards', 'decks'),
      ).toThrow('DB not initialized.');
    });

    it('should emit all items from both stores', async () => {
      await service['db']!.table('cards').bulkAdd(mockCards);
      await service['db']!.table('decks').bulkAdd(mockDecks);

      const result = await firstValueFrom(
        service.watchAllCombined<FlashCard, Deck, 'cards', 'decks'>('cards', 'decks').pipe(take(1)),
      );

      expect(result[0]).toHaveLength(mockCards.length);
      expect(result[0]).toEqual(expect.arrayContaining(mockCards));

      expect(result[1]).toHaveLength(mockDecks.length);
      expect(result[1]).toEqual(expect.arrayContaining(mockDecks));
    });

    it('should emit again when the first store changes', async () => {
      const emissions: [FlashCard[], Deck[]][] = [];

      const subscription = service
        .watchAllCombined<FlashCard, Deck, 'cards', 'decks'>('cards', 'decks')
        .subscribe((value) => emissions.push(value));

      try {
        await vi.waitFor(() => {
          expect(emissions).toEqual([[[], []]]);
        });

        await service['db']!.table('cards').add(mockCard);

        await vi.waitFor(() => {
          expect(emissions).toHaveLength(2);
        });

        expect(emissions[1]).toEqual([[mockCard], []]);
      } finally {
        subscription.unsubscribe();
      }
    });

    it('should emit again when the second store changes', async () => {
      const emissions: [FlashCard[], Deck[]][] = [];

      const subscription = service
        .watchAllCombined<FlashCard, Deck, 'cards', 'decks'>('cards', 'decks')
        .subscribe((value) => emissions.push(value));

      try {
        await vi.waitFor(() => {
          expect(emissions).toEqual([[[], []]]);
        });

        await service['db']!.table('decks').add(mockDeck);

        await vi.waitFor(() => {
          expect(emissions).toHaveLength(2);
        });

        expect(emissions[1]).toEqual([[], [mockDeck]]);
      } finally {
        subscription.unsubscribe();
      }
    });
  });
});
