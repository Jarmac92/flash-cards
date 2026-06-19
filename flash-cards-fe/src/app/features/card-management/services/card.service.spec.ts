import { TestBed } from '@angular/core/testing';
import { CardService } from './card.service';
import { DbService, HttpService, SyncService } from '../../../core/services';
import { firstValueFrom, of } from 'rxjs';
import {
  createMockDbService,
  createMockHttpService,
  createMockSyncService,
} from '../../../../test/mocks';
import {
  mockBlocks,
  mockCard,
  mockCardDto,
  mockCardRequest,
  mockCardRequestEmptyDeckCards,
  mockDeckCard1,
} from '../../../../test/data';
import { createMockDeckCardService } from '../../../../test/mocks/deck-card.service.mock';
import { DeckCardService } from '../../deck-management/deck-card.service';
import { mockCardSync, mockCardSyncs } from '../../../../test/data/card-sync';
import { createCard } from '../../../../test/factories';
import { mockPullCardsRequest } from '../../../../test/data/pull-cards-request';

describe('CardService', () => {
  let service: CardService;
  let sync: ReturnType<typeof createMockSyncService>;
  let db: ReturnType<typeof createMockDbService>;
  let http: ReturnType<typeof createMockHttpService>;
  let deckCardService: ReturnType<typeof createMockDeckCardService>;

  beforeEach(() => {
    db = createMockDbService();
    sync = createMockSyncService();
    http = createMockHttpService();
    deckCardService = createMockDeckCardService();

    TestBed.configureTestingModule({
      providers: [
        CardService,
        { provide: DbService, useValue: db },
        { provide: HttpService, useValue: http },
        { provide: SyncService, useValue: sync },
        { provide: DeckCardService, useValue: deckCardService },
      ],
    });
    service = TestBed.inject(CardService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('refreshes cards and blocks from indexed db', async () => {
    db.getAll.mockImplementation((table: string) => {
      if (table === 'cards') return of([mockCard]);
      if (table === 'blocks') return of(mockBlocks);
      return of([]);
    });

    await firstValueFrom(service.refresh());

    expect(service.getCard(mockCard.id)).toEqual(mockCard);
    expect(service.getBlocks(mockCard.id)).toEqual(mockBlocks);
  });

  it('pulls data from backend and updates front end', async () => {
    http.post.mockReturnValue(of(mockCardSyncs));

    db.bulkPut.mockReturnValue(of(undefined));

    deckCardService.refresh.mockReturnValue(of(undefined));

    db.getAll.mockImplementation((table: string) => {
      if (table === 'cards') return of([mockCard]);
      if (table === 'blocks') return of(mockBlocks);
      return of([]);
    });

    await firstValueFrom(service.pull(mockPullCardsRequest));

    expect(service.getCard(mockCardDto.id)).toEqual(mockCard);
    expect(service.getBlocks(mockCardDto.id)).toEqual(mockBlocks);
  });

  it('applies backend card sync and sets current sequence', async () => {
    db.put.mockReturnValue(of(undefined));
    db.bulkPut.mockReturnValue(of(undefined));
    db.bulkDelete.mockReturnValue(of(undefined));

    deckCardService.getDeckCardsByCard.mockReturnValue([]);
    deckCardService.refresh.mockReturnValue(of(undefined));

    db.getAll.mockImplementation((table: string) => {
      if (table === 'cards') return of([mockCard]);
      if (table === 'blocks') return of(mockBlocks);
      return of([]);
    });

    sync.setCurrentSequence.mockReturnValue(of(undefined));

    await firstValueFrom(service.refreshFromSync(mockCardSync));

    expect(db.put).toHaveBeenCalledWith('cards', mockCard);
    expect(db.bulkPut).toHaveBeenCalledWith('blocks', mockBlocks);
    expect(sync.setCurrentSequence).toHaveBeenCalledWith(12);

    expect(service.getCard(mockCard.id)).toEqual(mockCard);
  });

  it('does not refresh deck cards when sync has no deck cards', async () => {
    const syncWithoutDeckCards = {
      ...mockCardSync,
      deckCards: [],
    };

    db.put.mockReturnValue(of(undefined));
    db.bulkPut.mockReturnValue(of(undefined));
    db.getAll.mockImplementation((table: string) => {
      if (table === 'cards') return of([mockCard]);
      if (table === 'blocks') return of(mockBlocks);
      return of([]);
    });
    sync.setCurrentSequence.mockReturnValue(of(undefined));

    await firstValueFrom(service.refreshFromSync(syncWithoutDeckCards));

    expect(deckCardService.refresh).not.toHaveBeenCalled();
  });

  it('adds a card, blocks, deck cards, refreshes, and queues sync service', async () => {
    db.add.mockReturnValue(of(undefined));
    db.bulkAdd.mockReturnValue(of(undefined));

    deckCardService.refresh.mockReturnValue(of(undefined));

    db.getAll.mockImplementation((table: string) => {
      if (table === 'cards') return of([mockCard]);
      if (table === 'blocks') return of(mockBlocks);
      return of([]);
    });
    sync.addToQueue.mockReturnValue(of(undefined));

    await firstValueFrom(service.add(mockCardRequest));

    expect(db.add).toHaveBeenCalledWith('cards', mockCardRequest.card);
    expect(db.bulkAdd).toHaveBeenCalledWith('blocks', mockCardRequest.blocks);
    expect(db.bulkAdd).toHaveBeenCalledWith('deckCards', mockCardRequest.deckCards);

    expect(sync.addToQueue).toHaveBeenCalledWith(
      expect.objectContaining({
        method: 'POST',
        path: 'card/create',
        payload: mockCardRequest,
        status: 'Pending',
      }),
    );

    expect(service.getCard(mockCard.id)).toEqual(mockCard);
    expect(service.getBlocks(mockCard.id)).toEqual(mockBlocks);
  });

  it('queues sync even when adding a card without deck cards', async () => {
    db.add.mockReturnValue(of(undefined));
    db.bulkAdd.mockReturnValue(of(undefined));
    db.getAll.mockImplementation((table: string) => {
      if (table === 'cards') return of([mockCard]);
      if (table === 'blocks') return of(mockBlocks);
      return of([]);
    });
    sync.addToQueue.mockReturnValue(of(undefined));

    await firstValueFrom(service.add(mockCardRequestEmptyDeckCards));

    expect(db.bulkAdd).not.toHaveBeenCalledWith('deckCards', []);
    expect(deckCardService.refresh).not.toHaveBeenCalled();

    expect(sync.addToQueue).toHaveBeenCalledWith(
      expect.objectContaining({
        method: 'POST',
        path: 'card/create',
        payload: mockCardRequestEmptyDeckCards,
      }),
    );
  });

  it('puts card changes and queues edit sync', async () => {
    db.put.mockReturnValue(of(undefined));
    db.bulkPut.mockReturnValue(of(undefined));

    deckCardService.getDeckCardsByCard.mockReturnValue([mockDeckCard1]);
    deckCardService.refresh.mockReturnValue(of(undefined));
    
    db.bulkDelete.mockReturnValue(of(undefined));
    db.bulkPut.mockReturnValue(of(undefined));

    sync.addToQueue.mockReturnValue(of(undefined));

    db.getAll.mockImplementation((table: string) => {
      if (table === 'cards') return of([mockCard]);
      if (table === 'blocks') return of(mockBlocks);
      return of([]);
    });

    await firstValueFrom(service.edit(mockCardRequest));

    expect(db.put).toHaveBeenCalledWith('cards', mockCardRequest.card);
    expect(db.bulkPut).toHaveBeenCalledWith('blocks', mockCardRequest.blocks);

    expect(db.bulkDelete).toHaveBeenCalledWith('deckCards', [[mockDeckCard1.deckId, mockDeckCard1.cardId]]);
    expect(db.bulkPut).toHaveBeenCalledWith('deckCards', mockCardRequest.deckCards);

    expect(sync.addToQueue).toHaveBeenCalledWith(
      expect.objectContaining({
        method: 'PATCH',
        path: 'card/edit',
        payload: mockCardRequest,
        status: 'Pending',
      }),
    );

    expect(service.getCard(mockCard.id)).toEqual(mockCard);
    expect(service.getBlocks(mockCard.id)).toEqual(mockBlocks);
  });

  it('queues edit sync when there are no deck cards', async () => {
    db.put.mockReturnValue(of(undefined));
    db.bulkPut.mockReturnValue(of(undefined));
    db.getAll.mockImplementation((table: string) => {
      if (table === 'cards') return of([mockCard]);
      if (table === 'blocks') return of(mockBlocks);
      return of([]);
    });
    sync.addToQueue.mockReturnValue(of(undefined));

    await firstValueFrom(service.edit(mockCardRequestEmptyDeckCards));

    expect(db.bulkDelete).not.toHaveBeenCalled();
    expect(deckCardService.refresh).not.toHaveBeenCalled();

    expect(sync.addToQueue).toHaveBeenCalledWith(
      expect.objectContaining({
        method: 'PATCH',
        path: 'card/edit',
        payload: mockCardRequestEmptyDeckCards,
      }),
    );
  });

  it('soft deletes card locally and queues delete sync', async () => {
    const deletedCard = createCard({
      deletedAt: new Date(),
    });

    db.put.mockReturnValue(of(undefined));
    db.getAll.mockImplementation((table: string) => {
      if (table === 'cards') return of([deletedCard]);
      if (table === 'blocks') return of(mockBlocks);
      return of([]);
    });
    sync.addToQueue.mockReturnValue(of(undefined));

    await firstValueFrom(service.delete(deletedCard));

    expect(db.put).toHaveBeenCalledWith('cards', deletedCard);

    expect(sync.addToQueue).toHaveBeenCalledWith(
      expect.objectContaining({
        method: 'PATCH',
        path: 'card/delete',
        payload: { id: deletedCard.id },
        status: 'Pending',
      }),
    );

    expect(service.getCard(deletedCard.id)?.deletedAt).toEqual(deletedCard.deletedAt);
  });
});
