import { TestBed } from '@angular/core/testing';

import { CardProgressService } from './card-progress.service';
import {
  createMockDbService,
  createMockHttpService,
  createMockSyncService,
} from '../../../../test/mocks';
import { DbService, HttpService, SyncService } from '../../../core/services';
import { firstValueFrom, of } from 'rxjs';
import { mockProgress, mockProgressSync, mockPullProgressRequest } from '../../../../test/data';
import { mockReviewRequest } from '../../../../test/data/review-progress-request';
import { CardProgress } from '../models';
import { mockResetRequest } from '../../../../test/data/reset-progress-request';

describe('Progress', () => {
  let service: CardProgressService;
  let sync: ReturnType<typeof createMockSyncService>;
  let db: ReturnType<typeof createMockDbService>;
  let http: ReturnType<typeof createMockHttpService>;

  beforeEach(() => {
    db = createMockDbService();
    sync = createMockSyncService();
    http = createMockHttpService();

    TestBed.configureTestingModule({
      providers: [
        CardProgressService,
        { provide: DbService, useValue: db },
        { provide: HttpService, useValue: http },
        { provide: SyncService, useValue: sync },
      ],
    });
    service = TestBed.inject(CardProgressService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('refreshes progress from indexed db', async () => {
    db.getAll.mockImplementation((table: string) => {
      if (table === 'progress') return of([mockProgress]);
      return of([]);
    });

    await firstValueFrom(service.refresh());

    expect(service.getDeckProgress(mockProgress.deckId, mockProgress.deckListId)).toEqual(
      [mockProgress]
    );
  });

  it('pulls data from backend and updates front end', async () => {
    http.post.mockReturnValue(of([mockProgress]));
    db.bulkPut.mockReturnValue(of(undefined));

    db.getAll.mockImplementation((table: string) => {
      if (table === 'progress') return of([mockProgress]);
      return of([]);
    });

    await firstValueFrom(service.pull(mockPullProgressRequest.ids));

    expect(http.post).toHaveBeenCalledWith('progress/pull', mockPullProgressRequest.ids);

    expect(db.bulkPut).toHaveBeenCalledWith('progress', [mockProgress]);

    expect(service.getDeckProgress(mockProgress.deckId, mockProgress.deckListId)).toEqual(
      [mockProgress]
    );
  });

  it('applies backend progress sync and sets current sequence', async () => {
    db.bulkPut.mockReturnValue(of(undefined));

    db.getAll.mockImplementation((table: string) => {
      if (table === 'progress') return of([mockProgress]);
      return of([]);
    });

    sync.setCurrentSequence.mockReturnValue(of(undefined));

    await firstValueFrom(service.refreshFromSync(mockProgressSync));

    expect(db.bulkPut).toHaveBeenCalledWith('progress', [mockProgress]);

    expect(sync.setCurrentSequence).toHaveBeenCalledWith(9);

    expect(service.getDeckProgress(mockProgress.deckId, mockProgress.deckListId)).toEqual(
      [mockProgress]
    );
  });

  it('reviews progress, refreshes, and queues sync service', async () => {
    db.put.mockReturnValue(of(undefined));

    db.getAll.mockImplementation((table: string) => {
      if (table === 'progress') return of([mockProgress]);
      return of([]);
    });

    sync.addToQueue.mockReturnValue(of(undefined));

    await firstValueFrom(service.review(mockReviewRequest));

    expect(db.put).toHaveBeenCalledWith('progress', mockReviewRequest.progress);

    expect(sync.addToQueue).toHaveBeenCalledWith(
      expect.objectContaining({
        method: 'POST',
        path: 'progress/review',
        payload: mockReviewRequest,
        status: 'Pending',
      }),
    );

    expect(service.getDeckProgress(mockProgress.deckId, mockProgress.deckListId)).toEqual(
      [mockProgress]
    );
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
    db.bulkPut.mockReturnValue(of(undefined));

    const resetProgress: CardProgress = {
      ...mockProgress,
      interval: 0,
      intervalUnit: 'Days',
      lastReviewed: null,
      nextReview: mockResetRequest.nextReview,
      reviewCount: 0,
    };

    db.getAll.mockImplementation((table: string) => {
      if (table === 'progress') return of([resetProgress]);
      return of([]);
    });

    sync.addToQueue.mockReturnValue(of(undefined));

    await firstValueFrom(service.refresh());

    await firstValueFrom(service.reset(mockResetRequest));

    expect(db.bulkPut).toHaveBeenCalledWith('progress', [resetProgress]);

    expect(sync.addToQueue).toHaveBeenCalledWith(
      expect.objectContaining({
        method: 'POST',
        path: 'progress/reset',
        payload: mockResetRequest,
        status: 'Pending',
      }),
    );

    expect(service.getDeckProgress(mockProgress.deckId, mockProgress.deckListId)).toEqual([
      resetProgress,
    ]);
  });
});
