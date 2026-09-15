import { DestroyRef, Injectable } from '@angular/core';
import {
  catchError,
  concatMap,
  exhaustMap,
  from,
  last,
  map,
  Observable,
  of,
  Subject,
  switchMap,
  take,
  throwError,
  timer,
} from 'rxjs';
import { DbService, HttpService, LocalStateService } from '.';
import {
  ChangesResponse,
  OfflineRequest,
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
  private syncTrigger = new Subject<void>();

  constructor(
    private http: HttpService,
    private db: DbService,
    private destroyRef: DestroyRef,
    private syncDataHandler: SyncDataHandlerService,
    private localState: LocalStateService,
  ) {
    this.syncTrigger
      .pipe(
        exhaustMap(() => this.runSync().pipe(catchError(() => of(void 0)))),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();

    timer(0, 60_000)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.requestSync());
  }

  requestSync(): void {
    this.syncTrigger.next();
  }

  runSync(): Observable<void> {
    return this.localState.getCurrentSequence().pipe(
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
      map(() => void 0),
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
        .pipe(switchMap((res) => this.syncDataHandler.fullSync(res)));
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

  getQueue(): Observable<OfflineRequest[]> {
    return this.db
      .getAll('queue')
      .pipe(map((reqs) => [...reqs].sort((a, b) => a.createdAt.getTime() - b.createdAt.getTime())));
  }

  addToQueue(req: OfflineRequest): Observable<void> {
    return this.db.add('queue', req);
  }

  deleteFromQueue(req: OfflineRequest): Observable<void> {
    return this.db.delete('queue', req.id);
  }

  syncQueue(): Observable<void> {
    return this.getQueue().pipe(
      concatMap((reqs) => from([...reqs].filter((x) => x.status === 'Pending'))),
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
          const status = err.status === HttpStatusCode.Conflict ? 'Conflict' : 'Failed';

          return this.db.put('queue', { ...req, status });
        }

        return throwError(() => err);
      }),
      map(() => void 0),
    );
  }
}
