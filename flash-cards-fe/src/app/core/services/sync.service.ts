import { DestroyRef, inject, Injectable } from '@angular/core';
import {
  BehaviorSubject,
  catchError,
  concatMap,
  defer,
  EMPTY,
  exhaustMap,
  finalize,
  from,
  last,
  map,
  Observable,
  of,
  Subject,
  switchMap,
  take,
  tap,
  throwError,
  timer,
} from 'rxjs';
import { DbService, HttpService, LocalStateService } from '.';
import {
  ApiProblem,
  ChangesResponse,
  ConflictProblem,
  OfflineRequest,
  PendingOfflineRequest,
  SyncChangeMapper,
  SyncHealthResponseDto,
} from '../models';
import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { SyncDataHandlerService } from './sync-data-handler.service';
import { CardSync } from '../../features/cards/api';
import { DeckSync } from '../../features/decks/api';
import { CardProgressSync } from '../../features/card-progress/api';
import { FullSync } from '../models/responses/full-sync.model';

export type SyncData = CardSync | DeckSync | CardProgressSync;

@Injectable({
  providedIn: 'root',
})
export class SyncService {
  private readonly http = inject(HttpService);
  private readonly db = inject(DbService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly syncDataHandler = inject(SyncDataHandlerService);
  private readonly localState = inject(LocalStateService);

  private syncTrigger = new Subject<void>();
  readonly queue$ = this.db
    .watchAll<OfflineRequest, 'queue'>('queue')
    .pipe(map((reqs) => [...reqs].sort((a, b) => b.createdAt.getTime() - a.createdAt.getTime())));

  private readonly syncing = new BehaviorSubject(false);
  readonly isSyncing$ = this.syncing.asObservable();

  constructor() {
    this.syncTrigger
      .pipe(
        exhaustMap(() => this.runSync().pipe(catchError(() => of(void 0)))),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();

    timer(0, 60_000)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.requestSync();
      });
  }

  requestSync(): void {
    this.syncTrigger.next();
  }

  private syncLock(operation: () => Observable<void>): Observable<void> {
    return defer(() => {
      if (this.syncing.value) {
        return EMPTY;
      }

      this.syncing.next(true);

      return operation().pipe(finalize(() => this.syncing.next(false)));
    });
  }

  runSync(): Observable<void> {
    return this.syncLock(() =>
      this.localState.getCurrentSequence().pipe(
        switchMap((sequence) =>
          this.http.post<SyncHealthResponseDto>('sync/health', {
            currentSequence: sequence,
          }),
        ),
        switchMap((health) => {
          if (health.syncNeeded) {
            return this.getChanges();
          }
          return of(void 0);
        }),
        switchMap(() => this.syncQueue()),
      ),
    );
  }

  getChanges(): Observable<void> {
    return this.localState.getCurrentSequence().pipe(
      switchMap((sequence) =>
        this.http.post<ChangesResponse>('sync/changes', { currentSequence: sequence }),
      ),
      switchMap((res) => this.handleSyncUpdate(res)),
      take(1),
    );
  }

  handleSyncUpdate(res: ChangesResponse): Observable<void> {
    if (res.needFullSync) {
      return this.http
        .get<FullSync>('sync/full')
        .pipe(switchMap((response) => this.syncDataHandler.fullSync(response)));
    }

    if (res.changes.length === 0) {
      return of(void 0);
    }

    const changes = res.changes
      .map((change) => SyncChangeMapper.fromDto(change))
      .sort((a, b) => a.sequence - b.sequence);

    const latestSequence = changes.at(-1)!.sequence;

    return this.syncDataHandler
      .pullChanges(changes)
      .pipe(switchMap((data) => this.syncDataHandler.applyChanges(data, latestSequence)));
  }

  manualFullSync(): Observable<void> {
    return this.syncLock(() =>
      this.http
        .get<FullSync>('sync/full')
        .pipe(switchMap((response) => this.syncDataHandler.fullSync(response))),
    );
  }

  getQueue(): Observable<OfflineRequest[]> {
    return this.db
      .getAll('queue')
      .pipe(map((reqs) => [...reqs].sort((a, b) => b.createdAt.getTime() - a.createdAt.getTime())));
  }

  addToQueue(req: PendingOfflineRequest): Observable<void> {
    return this.db.add('queue', req);
  }

  updateQueue(req: PendingOfflineRequest): Observable<void> {
    return this.db.put('queue', req);
  }

  deleteFromQueue(req: OfflineRequest): Observable<void> {
    return this.db.delete('queue', req.id);
  }

  syncQueue(): Observable<void> {
    return this.getQueue().pipe(
      concatMap((reqs) => from([...reqs].filter((x) => x.queueStatus === 'Pending'))),
      concatMap((req) => this.handleRequest(req)),
      last(undefined, void 0),
      map(() => void 0),
    );
  }

  handleRequest(req: OfflineRequest): Observable<void> {
    return this.http.request<SyncData | SyncData[]>(req.method, req.path, req.payload).pipe(
      concatMap((response) => {
        if (!response.body) {
          return throwError(() => new Error('Sync response body was empty.'));
        }

        return this.syncDataHandler.handleRefresh(response.body);
      }),
      concatMap(() => this.db.delete('queue', req.id)),

      catchError((err: unknown) => {
        if (err instanceof HttpErrorResponse) {
          if (err.status === 0) {
            return throwError(() => err);
          }

          if (err.status === HttpStatusCode.Conflict) {
            return this.db.put('queue', {
              ...req,
              queueStatus: 'Conflict',
              error: err.error as ConflictProblem<unknown>,
            });
          }

          return this.db.put('queue', {
            ...req,
            queueStatus: 'Failed',
            error: err.error as ApiProblem,
          });
        }

        return throwError(() => err);
      }),
      map(() => void 0),
    );
  }
}
