import { TestBed } from '@angular/core/testing';

import { CardProgressService } from './card-progress.service';
import {
  createMockDbService,
  createMockHttpService,
  createMockLocalStateService,
  createMockSyncService,
} from '../../../../test/mocks';
import { DbService, HttpService, LocalStateService, SyncService } from '../../../core/services';
import { firstValueFrom, of } from 'rxjs';
import { mockDeck, mockProgress } from '../../../../test/data';
import { mockReviewRequest } from '../../../../test/data/review-progress-request';
import { CardProgress } from '../models';
import { mockResetRequest } from '../../../../test/data/reset-progress-request';

describe('Progress', () => {
  let service: CardProgressService;
  let sync: ReturnType<typeof createMockSyncService>;
  let db: ReturnType<typeof createMockDbService>;
  let http: ReturnType<typeof createMockHttpService>;
  let localState: ReturnType<typeof createMockLocalStateService>;

  beforeEach(() => {
    db = createMockDbService();
    sync = createMockSyncService();
    http = createMockHttpService();
    localState = createMockLocalStateService();

    TestBed.configureTestingModule({
      providers: [
        CardProgressService,
        { provide: DbService, useValue: db },
        { provide: HttpService, useValue: http },
        { provide: SyncService, useValue: sync },
        { provide: LocalStateService, useValue: localState },
      ],
    });
    service = TestBed.inject(CardProgressService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('refreshes progress from local state', async () => {
    localState.refreshProgress.mockReturnValue(of(void 0));

    await firstValueFrom(service.refresh());

    expect(localState.refreshProgress).toHaveBeenCalledOnce();
  });

  it('gets progress from local state', () => {
    localState.getDeckProgress.mockReturnValue([mockProgress]);

    const result = service.getDeckProgress(mockProgress.deckId, mockProgress.deckListId);

    expect(localState.getDeckProgress).toHaveBeenCalledWith(
      mockProgress.deckId,
      mockProgress.deckListId,
    );

    expect(result).toEqual([mockProgress]);
  });

  it('reviews progress, refreshes, and queues sync service', async () => {
    db.put.mockReturnValue(of(undefined));

    db.getAll.mockImplementation((table: string) => {
      if (table === 'progress') return of([mockProgress]);
      return of([]);
    });

    sync.addToQueue.mockReturnValue(of(undefined));

    localState.getDeckProgress.mockReturnValue([mockProgress]);

    db.get.mockReturnValue([mockDeck]);

    await firstValueFrom(service.review(mockReviewRequest));

    expect(db.put).toHaveBeenCalledWith('progress', mockReviewRequest.progress);

    expect(sync.addToQueue).toHaveBeenCalledWith(
      expect.objectContaining({
        method: 'POST',
        path: 'progress/review',
        payload: mockReviewRequest,
        queueStatus: 'Pending',
      }),
    );

    expect(service.getDeckProgress(mockProgress.deckId, mockProgress.deckListId)).toEqual([
      mockProgress,
    ]);
  });

  it('reset does nothing when there is no progress to reset', async () => {
    await firstValueFrom(
      service.reset({
        deckId: 'missing-deck',
        deckListId: 'missing-deck-list',
        nextReview: new Date('2026-08-17T00:00:00Z'),
      }),
    );

    expect(db.bulkPut).not.toHaveBeenCalled();
    expect(sync.addToQueue).not.toHaveBeenCalled();
  });

  it('resets progress, refreshes, and queues sync service', async () => {
    const resetProgress: CardProgress = {
      ...mockProgress,
      interval: 0,
      intervalUnit: 'Days',
      lastReviewed: null,
      nextReview: mockResetRequest.nextReview,
      reviewCount: 0,
    };

    localState.refreshProgress.mockReturnValue(of(undefined));

    sync.addToQueue.mockReturnValue(of(undefined));

    localState.getDeckProgress.mockReturnValue([resetProgress]);

    db.get.mockReturnValue([mockDeck]);

    await firstValueFrom(service.refresh());

    await firstValueFrom(service.reset(mockResetRequest));

    expect(db.bulkPut).toHaveBeenCalledWith('progress', [resetProgress]);

    expect(sync.addToQueue).toHaveBeenCalledWith(
      expect.objectContaining({
        method: 'POST',
        path: 'progress/reset',
        payload: mockResetRequest,
        queueStatus: 'Pending',
      }),
    );

    expect(service.getDeckProgress(mockProgress.deckId, mockProgress.deckListId)).toEqual([
      resetProgress,
    ]);
  });
});
