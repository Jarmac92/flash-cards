import { TestBed } from '@angular/core/testing';
import { DexieService } from './dexie.service';
import Dexie from 'dexie';
import { firstValueFrom } from 'rxjs';
import { CardProgress } from '../../features/cards/models';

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
    };

    await firstValueFrom(service.add('cards', card));
    await firstValueFrom(service.delete('cards', card.id));

    const result = await firstValueFrom(service.get('cards', card.id));

    expect(result).toBeUndefined();
  });

  it('should bulk add and bulk get items', async () => {
    const cards = [
      { id: 'card-1', name: 'One', createdAt: new Date(), updatedAt: new Date(), deletedAt: null },
      { id: 'card-2', name: 'Two', createdAt: new Date(), updatedAt: new Date(), deletedAt: null },
    ];

    await firstValueFrom(service.bulkAdd('cards', cards));

    const result = await firstValueFrom(service.bulkGet('cards', ['card-1', 'card-2']));

    expect(result).toEqual(cards);
  });

  it('should get progress based on composite key', async () => {
    const progress: CardProgress = {
      cardId: 'card-1',
      deckId: 'deck-1',
      deckListId: 'deckList-1',
      lastReviewed: null,
      nextReview: new Date(),
      interval: 5,
      intervalUnit: 'Minutes',
      reviewCount: 0,
    };

    await firstValueFrom(service.add('progress', progress));

    const result = await firstValueFrom(
      service.get('progress', [progress.cardId, progress.deckId, progress.deckListId]),
    );

    expect(result).toEqual(progress);
  });

  it('should get a table as an array', async () => {
    const now = new Date('2026-01-01T00:00:00Z');

    const cards = [
      { id: 'card-1', name: 'One', createdAt: now, updatedAt: now, deletedAt: null },
      { id: 'card-2', name: 'Two', createdAt: now, updatedAt: now, deletedAt: null },
      { id: 'card-3', name: 'Three', createdAt: now, updatedAt: now, deletedAt: null },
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
});
