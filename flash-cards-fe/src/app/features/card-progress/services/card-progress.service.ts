import { inject, Injectable } from '@angular/core';
import { from, Observable, of, switchMap } from 'rxjs';
import { CardProgress, DeckContext } from '../models';
import { DbService, LocalStateService, SyncService } from '../../../core/services';
import { ResetProgressRequest, ReviewProgressRequest } from '../api';
import { FlashCard } from '../../cards/models';

@Injectable({
  providedIn: 'root',
})
export class CardProgressService {
  private readonly sync = inject(SyncService);
  private readonly db = inject(DbService);
  private readonly localState = inject(LocalStateService);

  public readonly progress$ = this.localState.progress$;

  refresh(): Observable<void> {
    return this.localState.refreshProgress();
  }

  getDeckProgress(
    deckId: string,
    deckListId: string = DeckContext.DeckOnly,
  ): CardProgress[] | undefined {
    return this.localState.getDeckProgress(deckId, deckListId);
  }

  review(request: ReviewProgressRequest): Observable<void> {
    return this.db.put('progress', request.progress).pipe(
      switchMap(() => this.refresh()),
      switchMap(() => from(this.db.get('cards', request.progress.cardId))),
      switchMap((card) => {
        if (!card) {
          throw new Error(`Review card not found.`);
        }

        return this.sync.addToQueue({
          id: crypto.randomUUID(),
          method: 'POST',
          path: 'progress/review',
          payload: request,
          createdAt: new Date(),
          queueStatus: 'Pending',
          displayName: card.name,
          displayOperation: 'Review Card',
        });
      }),
    );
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

    return this.db.bulkPut('progress', resetProgress).pipe(
      switchMap(() => this.refresh()),
      switchMap(() => from(this.db.get('deck', request.deckId))),
      switchMap((deck) => {
        if (!deck) {
          throw new Error('Deck to reset not found');
        }

        return this.sync.addToQueue({
          id: crypto.randomUUID(),
          method: 'POST',
          path: 'progress/reset',
          payload: request,
          createdAt: new Date(),
          queueStatus: 'Pending',
          displayName: deck.name,
          displayOperation: 'Reset Deck',
        });
      }),
    );
  }
}
