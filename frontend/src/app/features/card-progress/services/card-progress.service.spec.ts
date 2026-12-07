import { TestBed } from '@angular/core/testing';

import { CardProgressService } from './card-progress.service';
import {
  createMockDbService,
  createMockHttpService,
  createMockLocalStateService,
  createMockSyncService,
} from '../../../../test/mocks';
import { DbService, HttpService, LocalStateService, SyncService } from '../../../core/services';
import { firstValueFrom } from 'rxjs';
import { CardProgress } from '../models';
import {
  createDeck,
  createProgress,
  createResetProgressRequest,
  createReviewProgressRequest,
} from '../../../../test/factories';

describe('Progress', () => {
  let service: CardProgressService;
  let sync: ReturnType<typeof createMockSyncService>;
  let db: ReturnType<typeof createMockDbService>;
  let http: ReturnType<typeof createMockHttpService>;
  let localState: ReturnType<typeof createMockLocalStateService>;
  const mockProgress = createProgress();
  const mockDeck = createDeck();
  const mockReviewRequest = createReviewProgressRequest();
  const mockResetRequest = createResetProgressRequest();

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

  it('gets progress from local state', () => {
    localState.getDeckProgress.mockReturnValue([mockProgress]);

    const result = service.getDeckProgress(mockProgress.deckId, mockProgress.deckListId);

    expect(localState.getDeckProgress).toHaveBeenCalledWith(
      mockProgress.deckId,
      mockProgress.deckListId,
    );

    expect(result).toEqual([mockProgress]);
  });

  it('reviews progress and queues sync request', async () => {
    localState.getCardName.mockReturnValue('Test Card');

    await firstValueFrom(service.review(mockReviewRequest));

    expect(db.tx.put).toHaveBeenCalledWith('progress', mockReviewRequest.progress);

    expect(db.tx.add).toHaveBeenCalledWith(
      'queue',
      expect.objectContaining({
        method: 'POST',
        path: 'progress/review',
        payload: mockReviewRequest,
        queueStatus: 'Pending',
        displayName: 'Test Card',
        displayOperation: 'Review Card',
      }),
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

    expect(db.tx.bulkPut).not.toHaveBeenCalled();
    expect(db.tx.put).not.toHaveBeenCalled();
  });

  it('resets progress and queues sync service', async () => {
    const resetProgress: CardProgress = {
      ...mockProgress,
      interval: 0,
      intervalUnit: 'Days',
      lastReviewed: null,
      nextReview: mockResetRequest.nextReview,
      reviewCount: 0,
    };

    localState.getDeckProgress.mockReturnValue([resetProgress]);

    localState.getDeckName.mockReturnValue(mockDeck.name);

    await firstValueFrom(service.reset(mockResetRequest));

    expect(db.tx.bulkPut).toHaveBeenCalledWith('progress', [resetProgress]);

    expect(db.tx.add).toHaveBeenCalledWith(
      "queue",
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
