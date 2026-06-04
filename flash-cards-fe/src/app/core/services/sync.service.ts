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
import { DbService, HttpService } from '.';
import {
  ChangesResponse,
  OfflineRequest,
  SyncChange,
  SyncChangeMapper,
  SyncHealthResponseDto,
} from '../models';
import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

@Injectable({
  providedIn: 'root',
})
export class SyncService {
  private syncTrigger = new Subject<void>();

  constructor(
    private http: HttpService,
    private db: DbService,
    private destroyRef: DestroyRef,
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
    return this.getCurrentSequence().pipe(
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

  getCurrentSequence(): Observable<number> {
    return this.db
      .get('settings', 'sequence')
      .pipe(map((setting) => (setting?.value as number) ?? 0));
  }

  setCurrentSequence(sequence: number): Observable<void> {
    return this.db.put('settings', { key: 'sequence', value: sequence });
  }

  getChanges(): Observable<void> {
    return this.getCurrentSequence().pipe(
      switchMap((sequence) =>
        this.http.post<ChangesResponse>('sync/changes', { currentSequence: sequence }),
      ),
      switchMap((res) => this.handleSyncUpdate(res)),
      take(1),
    );
  }

  handleSyncUpdate(res: ChangesResponse): Observable<void> {
    if (res.needFullSync) {
      return this.fullSync();
    }

    if (res.changes.length === 0) {
      return of(void 0);
    }

    res.changes.sort((a,b) => a.sequence - b.sequence);

    const changes = res.changes.map((change) => SyncChangeMapper.fromDto(change));

    return from(changes).pipe(
      concatMap((change) => {
        if (change.operation === 'Delete') {
          return this.handleDelete(change);
        }

        return this.handlePull(change);
      }),
      last(undefined, void 0),
      switchMap(() => {
        const latest = Math.max(...res.changes.map((x) => x.sequence));
        return this.setCurrentSequence(latest);
      }),
    );
  }

  fullSync(): Observable<void> {
    return throwError(() => new Error('Not Yet Implemented'));
  }

  handleDelete(change: SyncChange): Observable<void> {
    return throwError(() => new Error('Not Yet Implemented'));
  }

  handlePull(change: SyncChange): Observable<void> {
    return throwError(() => new Error('Not Yet Implemented'));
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
    return this.http.request<unknown>(req.method, req.path, req.payload).pipe(
      concatMap(() => this.db.delete('queue', req.id)),

      catchError((err: HttpErrorResponse) => {
        if (err.status === HttpStatusCode.Conflict) {
          return this.db.put('queue', { ...req, status: 'Conflict' });
        }

        return this.db.put('queue', { ...req, status: 'Failed' });
      }),

      map(() => void 0),
    );
  }
}
