import { inject, Injectable } from '@angular/core';
import { Observable, of, switchMap } from 'rxjs';
import { CardProgress, DeckContext } from '../models';
import { DbService, LocalStateService } from '../../../core/services';
import { ResetProgressRequest, ReviewProgressRequest } from '../api';
import { OfflineRequest, PendingOfflineRequest } from '../../../core/models';

@Injectable({
  providedIn: 'root',
})
export class CardProgressService {
  private readonly db = inject(DbService);
  private readonly localState = inject(LocalStateService);

  public readonly progress$ = this.localState.progress$;

  getDeckProgress(
    deckId: string,
    deckListId: string = DeckContext.DeckOnly,
  ): CardProgress[] | undefined {
    return this.localState.getDeckProgress(deckId, deckListId);
  }

  review(request: ReviewProgressRequest): Observable<void> {
    return this.db.transaction(['progress', 'queue'], async (tx) => {
      await tx.put('progress', request.progress);

      const name = this.localState.getCardName(request.progress.cardId);

      if (!name) {
        throw new Error('Review card not found.');
      }

      const pendingRequest: OfflineRequest = {
        id: crypto.randomUUID(),
          method: 'POST',
          path: 'progress/review',
          payload: request,
          createdAt: new Date(),
          queueStatus: 'Pending',
          displayName: name,
          displayOperation: 'Review Card'
      }

      await tx.add('queue', pendingRequest);
    })
  }

  reset(request: ResetProgressRequest): Observable<void> {
    const progress = this.getDeckProgress(request.deckId, request.deckListId);

    if (!progress?.length) {
      return of(void 0);
    }

    const resetProgress = progress.map(
      (p) =>
        ({
          ...p,
          interval: 0,
          intervalUnit: 'Days',
          lastReviewed: null,
          nextReview: request.nextReview,
          reviewCount: 0,
        }) as CardProgress,
    );

    return this.db.transaction(['progress', 'queue'], async (tx) => {
      await tx.bulkPut('progress', resetProgress);

      const name = this.localState.getDeckName(request.deckId);

      if (!name) {
        throw new Error('Deck to reset not found.');
      }

      const pendingRequest: PendingOfflineRequest = {
        id: crypto.randomUUID(),
          method: 'POST',
          path: 'progress/reset',
          payload: request,
          createdAt: new Date(),
          queueStatus: 'Pending',
          displayName: name,
          displayOperation: 'Reset Deck'
      }

      await tx.add('queue', pendingRequest);
    })
  }
}
