import { Injectable } from '@angular/core';
import { BehaviorSubject, map, Observable, of, switchMap, tap } from 'rxjs';
import { CardProgress, CardProgressDto, CardProgressMapper, DeckContext } from '../models';
import { DbService, HttpService, SyncService } from '../../../core/services';
import { CardProgressSync, ResetProgressRequest, ReviewProgressRequest } from '../api';

@Injectable({
  providedIn: 'root',
})
export class CardProgressService {
  private progress = new BehaviorSubject<CardProgress[]>([]);
  public progress$ = this.progress.asObservable();

  public progressByStudyDeckMap = new Map<string, CardProgress[]>();

  constructor(
    private sync: SyncService,
    private http: HttpService,
    private db: DbService,
  ) {}

  refresh(): Observable<void> {
    return this.db.getAll('progress').pipe(
      tap((progress) => {
        this.progress.next(progress);
        this.progressByStudyDeckMap = this.createDeckMap(progress);
      }),
      map(() => void 0),
    );
  }

  getStudyKey(deckId: string, deckListId: string): string {
    return `${deckId}:${deckListId}`;
  }

  createDeckMap(progress: CardProgress[]): Map<string, CardProgress[]> {
    const progressMap = new Map<string, CardProgress[]>();

    for (let prog of progress) {
      const key = this.getStudyKey(prog.deckId, prog.deckListId);

      progressMap.get(key)?.push(prog) ?? progressMap.set(key, [prog]);
    }

    return progressMap;
  }

  getDeckProgress(
    deckId: string,
    deckListId: string = DeckContext.DeckOnly,
  ): CardProgress[] | undefined {
    const key = this.getStudyKey(deckId, deckListId);

    return this.progressByStudyDeckMap.get(key);
  }

  pull(request: string[]): Observable<void> {
    return this.http.post<CardProgressDto[]>('progress/pull', request).pipe(
      switchMap((data) => {
        const progress = data.map((x) => CardProgressMapper.fromDto(x));
        return this.db.bulkPut('progress', progress);
      }),
      switchMap(() => this.refresh()),
    );
  }

  refreshFromSync(progressSync: CardProgressSync): Observable<void> {
    return this.db
      .bulkPut(
        'progress',
        progressSync.progresses.map((x) => CardProgressMapper.fromDto(x)),
      )
      .pipe(
        switchMap(() =>
          progressSync.sequence !== undefined
            ? this.sync.setCurrentSequence(progressSync.sequence)
            : of(void 0),
        ),
        switchMap(() => this.refresh()),
      );
  }

  review(request: ReviewProgressRequest): Observable<void> {
    return this.db.put('progress', request.progress).pipe(
      switchMap(() => this.refresh()),
      switchMap(() =>
        this.sync.addToQueue({
          id: crypto.randomUUID(),
          method: 'POST',
          path: 'progress/review',
          payload: request,
          createdAt: new Date(),
          status: 'Pending',
        }),
      ),
    );
  }

  reset(request: ResetProgressRequest): Observable<void> {
    const progress = this.getDeckProgress(request.deckId, request.deckListId);

    if (!progress?.length) {
      return of(void 0);
    }

    const resetProgress = progress.map((p) => ({
      ...p,
      interval: 0,
      intervalUnit: 'Days',
      lastReviewed: null,
      nextReview: request.nextReview,
      reviewCount: 0,
    }) as CardProgress);

    return this.db.bulkPut('progress', resetProgress).pipe(
      switchMap(() => this.refresh()),
      switchMap(() =>
        this.sync.addToQueue({
          id: crypto.randomUUID(),
          method: 'POST',
          path: 'progress/reset',
          payload: request,
          createdAt: new Date(),
          status: 'Pending',
        }),
      ),
    );
  }
}
