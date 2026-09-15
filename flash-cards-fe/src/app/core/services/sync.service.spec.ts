import { TestBed } from '@angular/core/testing';
import { SyncData, SyncService } from './sync.service';
import {
  HttpErrorResponse,
  HttpResponse,
  HttpStatusCode,
  provideHttpClient,
  withInterceptors,
} from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { of, firstValueFrom, throwError, Subject } from 'rxjs';
import { errorInterceptor } from '../interceptors';
import { HttpService } from './http.service';
import { DbService } from './db.service';
import { OfflineRequest } from '../models';
import { Mock } from 'vitest';
import { LocalStateService } from './local-state.service';
import { createMockLocalStateService } from '../../../test/mocks';
import { createMockSyncDataHandlerService } from '../../../test/mocks/sync-data-handler.service.mock';
import { SyncDataHandlerService } from '.';

describe('SyncService', () => {
  let service: SyncService;
  let httpService: HttpService;
  let httpMock: HttpTestingController;
  let dbService: {
    get: Mock;
    put: Mock;
    add: Mock;
    delete: Mock;
    getAll: Mock;
  };
  let localState: ReturnType<typeof createMockLocalStateService>;
  let syncDataHandler: ReturnType<typeof createMockSyncDataHandlerService>;

  beforeEach(() => {
    dbService = {
      get: vi.fn(),
      put: vi.fn(),
      add: vi.fn(),
      delete: vi.fn(),
      getAll: vi.fn(),
    };
    localState = createMockLocalStateService();
    syncDataHandler = createMockSyncDataHandlerService();

    TestBed.configureTestingModule({
      providers: [
        SyncService,
        { provide: DbService, useValue: dbService },
        { provide: LocalStateService, useValue: localState },
        { provide: SyncDataHandlerService, useValue: syncDataHandler },
        HttpService,
        provideHttpClient(withInterceptors([errorInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    service = TestBed.inject(SyncService);
    httpService = TestBed.inject(HttpService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  describe('constructor sync trigger', () => {
    beforeEach(() => {
      vi.useFakeTimers();

      TestBed.resetTestingModule();

      TestBed.configureTestingModule({
        providers: [
          SyncService,
          { provide: HttpService, useValue: httpService },
          { provide: DbService, useValue: dbService },
        ],
      });
    });

    afterEach(() => {
      vi.useRealTimers();
      vi.restoreAllMocks();
      TestBed.resetTestingModule();
    });

    it('should run sync immediately from polling timer', () => {
      const runSyncSpy = vi.spyOn(SyncService.prototype, 'runSync').mockReturnValue(of(void 0));

      TestBed.inject(SyncService);

      vi.advanceTimersByTime(0);

      expect(runSyncSpy).toHaveBeenCalledTimes(1);
    });

    it('should not run overlapping syncs', () => {
      const syncSubject = new Subject<void>();

      const runSyncSpy = vi
        .spyOn(SyncService.prototype, 'runSync')
        .mockReturnValue(syncSubject.asObservable());

      const service = TestBed.inject(SyncService);

      service.requestSync();
      service.requestSync();
      service.requestSync();

      expect(runSyncSpy).toHaveBeenCalledTimes(1);

      syncSubject.complete();

      service.requestSync();

      expect(runSyncSpy).toHaveBeenCalledTimes(2);
    });
  });

  describe('runSync', () => {
    it('should run getChanges before syncQueue when sync is needed', async () => {
      localState.getCurrentSequence.mockReturnValue(of(5));
      vi.spyOn(httpService, 'post').mockReturnValue(of({ syncNeeded: true }));
      vi.spyOn(service, 'getChanges').mockReturnValue(of(void 0));
      vi.spyOn(service, 'syncQueue').mockReturnValue(of(void 0));

      await firstValueFrom(service.runSync());

      expect(localState.getCurrentSequence).toHaveBeenCalled();
      expect(httpService.post).toHaveBeenCalledWith('sync/health', {
        currentSequence: 5,
      });
      expect(service.getChanges).toHaveBeenCalled();
      expect(service.syncQueue).toHaveBeenCalled();
    });

    it('should skip getChanges when sync is not needed', async () => {
      localState.getCurrentSequence.mockReturnValue(of(5));
      vi.spyOn(httpService, 'post').mockReturnValue(of({ syncNeeded: false }));
      vi.spyOn(service, 'getChanges').mockReturnValue(of(void 0));
      vi.spyOn(service, 'syncQueue').mockReturnValue(of(void 0));

      await firstValueFrom(service.runSync());

      expect(service.getChanges).not.toHaveBeenCalled();
      expect(service.syncQueue).toHaveBeenCalled();
    });

    it('should not sync queue if health check fails', async () => {
      localState.getCurrentSequence.mockReturnValue(of(5));
      vi.spyOn(httpService, 'post').mockReturnValue(throwError(() => new Error('failed')));
      vi.spyOn(service, 'syncQueue').mockReturnValue(of(void 0));

      await expect(firstValueFrom(service.runSync())).rejects.toThrow('failed');

      expect(service.syncQueue).not.toHaveBeenCalled();
    });
  });

  describe('getChanges', () => {
    it('should run handleSyncUpdate after post', async () => {
      const response = { needFullSync: false, changes: [] };

      localState.getCurrentSequence.mockReturnValue(of(5));
      vi.spyOn(httpService, 'post').mockReturnValue(of(response));

      const handleSpy = vi.spyOn(service, 'handleSyncUpdate').mockReturnValue(of(void 0));

      await firstValueFrom(service.getChanges());

      expect(httpService.post).toHaveBeenCalledWith('sync/changes', {
        currentSequence: 5,
      });

      expect(handleSpy).toHaveBeenCalledWith(response);
    });

    it('should not run handleSyncUpdate after post failure', async () => {
      localState.getCurrentSequence.mockReturnValue(of(5));
      vi.spyOn(httpService, 'post').mockReturnValue(throwError(() => new Error('failed')));

      const handleSpy = vi.spyOn(service, 'handleSyncUpdate').mockReturnValue(of(void 0));

      await expect(firstValueFrom(service.getChanges())).rejects.toThrow('failed');

      expect(handleSpy).not.toHaveBeenCalled();
    });
  });

  describe('getQueue', () => {
    it('should return stored sync queue', async () => {
      const offline1: OfflineRequest = {
        id: '1',
        method: 'POST',
        path: 'mock/path',
        payload: {},
        createdAt: new Date('2026-01-02T00:00:00Z'),
        status: 'Pending',
      };

      const offline2: OfflineRequest = {
        id: '2',
        method: 'PUT',
        path: 'mock/path2',
        payload: {},
        createdAt: new Date('2026-01-01T00:00:00Z'),
        status: 'Failed',
      };

      vi.spyOn(dbService, 'getAll').mockReturnValue(of([offline1, offline2]));

      const result = await firstValueFrom(service.getQueue());

      expect(result).toEqual([offline2, offline1]);
    });
  });

  describe('addToQueue', () => {
    it('should add to queue', async () => {
      const offline1: OfflineRequest = {
        id: '1',
        method: 'POST',
        path: 'mock/path',
        payload: {},
        createdAt: new Date(),
        status: 'Pending',
      };

      const addSpy = vi.spyOn(dbService, 'add').mockReturnValue(of(void 0));

      await firstValueFrom(service.addToQueue(offline1));

      expect(addSpy).toHaveBeenCalledWith('queue', offline1);
    });
  });

  describe('deleteFromQueue', () => {
    it('should delete from queue', async () => {
      const offline1: OfflineRequest = {
        id: '1',
        method: 'POST',
        path: 'mock/path',
        payload: {},
        createdAt: new Date(),
        status: 'Pending',
      };

      const deleteSpy = vi.spyOn(dbService, 'delete').mockReturnValue(of(void 0));

      await firstValueFrom(service.deleteFromQueue(offline1));

      expect(deleteSpy).toHaveBeenCalledWith('queue', offline1.id);
    });
  });

  describe('syncQueue', () => {
    it('should only handle pending values', async () => {
      const offline1: OfflineRequest = {
        id: '1',
        method: 'POST',
        path: 'mock/path',
        payload: {},
        createdAt: new Date('2026-01-02T00:00:00Z'),
        status: 'Pending',
      };

      const offline2: OfflineRequest = {
        id: '2',
        method: 'PUT',
        path: 'mock/path2',
        payload: {},
        createdAt: new Date('2026-01-01T00:00:00Z'),
        status: 'Failed',
      };

      vi.spyOn(service, 'getQueue').mockReturnValue(of([offline2, offline1]));

      const requestSpy = vi.spyOn(service, 'handleRequest').mockReturnValue(of(void 0));

      await firstValueFrom(service.syncQueue());

      expect(requestSpy).toHaveBeenCalledWith(offline1);
      expect(requestSpy).toHaveBeenCalledTimes(1);
    });

    it('should call handle request with multiple pending values in order of oldest date first', async () => {
      const offline1: OfflineRequest = {
        id: '1',
        method: 'POST',
        path: 'mock/path',
        payload: {},
        createdAt: new Date('2026-01-02T00:00:00Z'),
        status: 'Pending',
      };

      const offline2: OfflineRequest = {
        id: '2',
        method: 'PUT',
        path: 'mock/path2',
        payload: {},
        createdAt: new Date('2026-01-01T00:00:00Z'),
        status: 'Pending',
      };

      const offline3: OfflineRequest = {
        id: '3',
        method: 'PATCH',
        path: 'mock/path3',
        payload: {},
        createdAt: new Date('2026-01-03T00:00:00Z'),
        status: 'Failed',
      };

      vi.spyOn(dbService, 'getAll').mockReturnValue(of([offline1, offline2, offline3]));

      const requestSpy = vi.spyOn(service, 'handleRequest').mockReturnValue(of(void 0));

      await firstValueFrom(service.syncQueue());

      expect(requestSpy).toHaveBeenNthCalledWith(1, offline2);
      expect(requestSpy).toHaveBeenNthCalledWith(2, offline1);
      expect(requestSpy).toHaveBeenCalledTimes(2);
    });

    it('should not call handle request if get queue fails', async () => {
      vi.spyOn(service, 'getQueue').mockReturnValue(throwError(() => new Error('failed')));

      const requestSpy = vi.spyOn(service, 'handleRequest').mockReturnValue(of(void 0));

      await expect(firstValueFrom(service.syncQueue())).rejects.toThrow('failed');

      expect(requestSpy).not.toHaveBeenCalled();
    });

    it('should return void when there are no pending requests', async () => {
      vi.spyOn(service, 'getQueue').mockReturnValue(of([]));

      const requestSpy = vi.spyOn(service, 'handleRequest').mockReturnValue(of(void 0));

      const result = await firstValueFrom(service.syncQueue());

      expect(result).toBeUndefined();
      expect(requestSpy).not.toHaveBeenCalled();
    });
  });

  describe('handleRequest', () => {
    const offline1: OfflineRequest = {
      id: '1',
      method: 'POST',
      path: 'mock/path',
      payload: {},
      createdAt: new Date('2026-01-02T00:00:00Z'),
      status: 'Pending',
    };

    const syncData = {} as SyncData;

    beforeEach(() => {
      vi.spyOn(syncDataHandler, 'handleRefresh').mockReturnValue(of(void 0));
    });

    it('should handle sync response and remove request from queue on success', async () => {
      vi.spyOn(httpService, 'request').mockReturnValue(
        of(
          new HttpResponse<SyncData>({
            status: 200,
            body: syncData,
          }),
        ),
      );

      const deleteSpy = vi.spyOn(dbService, 'delete').mockReturnValue(of(void 0));
      const putSpy = vi.spyOn(dbService, 'put').mockReturnValue(of(void 0));

      await firstValueFrom(service.handleRequest(offline1));

      expect(httpService.request).toHaveBeenCalledWith(
        offline1.method,
        offline1.path,
        offline1.payload,
      );

      expect(syncDataHandler.handleRefresh).toHaveBeenCalledWith(syncData);
      expect(deleteSpy).toHaveBeenCalledWith('queue', offline1.id);
      expect(putSpy).not.toHaveBeenCalled();
    });

    it('should update request status to Conflict on conflict error', async () => {
      vi.spyOn(httpService, 'request').mockReturnValue(
        throwError(
          () =>
            new HttpErrorResponse({
              status: HttpStatusCode.Conflict,
            }),
        ),
      );

      const deleteSpy = vi.spyOn(dbService, 'delete').mockReturnValue(of(void 0));
      const putSpy = vi.spyOn(dbService, 'put').mockReturnValue(of(void 0));

      await firstValueFrom(service.handleRequest(offline1));

      expect(syncDataHandler.handleRefresh).not.toHaveBeenCalled();
      expect(deleteSpy).not.toHaveBeenCalled();
      expect(putSpy).toHaveBeenCalledWith('queue', {
        ...offline1,
        status: 'Conflict',
      });
    });

    it('should update request status to Failed on non-conflict http error', async () => {
      vi.spyOn(httpService, 'request').mockReturnValue(
        throwError(
          () =>
            new HttpErrorResponse({
              status: HttpStatusCode.BadRequest,
            }),
        ),
      );

      const deleteSpy = vi.spyOn(dbService, 'delete').mockReturnValue(of(void 0));
      const putSpy = vi.spyOn(dbService, 'put').mockReturnValue(of(void 0));

      await firstValueFrom(service.handleRequest(offline1));

      expect(syncDataHandler.handleRefresh).not.toHaveBeenCalled();
      expect(deleteSpy).not.toHaveBeenCalled();
      expect(putSpy).toHaveBeenCalledWith('queue', {
        ...offline1,
        status: 'Failed',
      });
    });

    it('should throw if sync response body is empty', async () => {
      vi.spyOn(httpService, 'request').mockReturnValue(
        of(
          new HttpResponse<SyncData>({
            status: 200,
            body: null,
          }),
        ),
      );

      const deleteSpy = vi.spyOn(dbService, 'delete').mockReturnValue(of(void 0));
      const putSpy = vi.spyOn(dbService, 'put').mockReturnValue(of(void 0));

      await expect(firstValueFrom(service.handleRequest(offline1))).rejects.toThrow(
        'Sync response body was empty.',
      );

      expect(syncDataHandler.handleRefresh).not.toHaveBeenCalled();
      expect(deleteSpy).not.toHaveBeenCalled();
      expect(putSpy).not.toHaveBeenCalled();
    });

    it('should throw if handling sync response fails', async () => {
      vi.spyOn(httpService, 'request').mockReturnValue(
        of(
          new HttpResponse<SyncData>({
            status: 200,
            body: syncData,
          }),
        ),
      );

      vi.spyOn(syncDataHandler, 'handleRefresh').mockReturnValue(
        throwError(() => new Error('refresh failed')),
      );

      const deleteSpy = vi.spyOn(dbService, 'delete').mockReturnValue(of(void 0));
      const putSpy = vi.spyOn(dbService, 'put').mockReturnValue(of(void 0));

      await expect(firstValueFrom(service.handleRequest(offline1))).rejects.toThrow(
        'refresh failed',
      );

      expect(deleteSpy).not.toHaveBeenCalled();
      expect(putSpy).not.toHaveBeenCalled();
    });

    it('should throw if removing request from queue fails', async () => {
      vi.spyOn(httpService, 'request').mockReturnValue(
        of(
          new HttpResponse<SyncData>({
            status: 200,
            body: syncData,
          }),
        ),
      );

      vi.spyOn(dbService, 'delete').mockReturnValue(throwError(() => new Error('delete failed')));

      const putSpy = vi.spyOn(dbService, 'put').mockReturnValue(of(void 0));

      await expect(firstValueFrom(service.handleRequest(offline1))).rejects.toThrow(
        'delete failed',
      );

      expect(syncDataHandler.handleRefresh).toHaveBeenCalledWith(syncData);
      expect(putSpy).not.toHaveBeenCalled();
    });

    it('should throw if http returns error and updating queue status fails', async () => {
      vi.spyOn(httpService, 'request').mockReturnValue(
        throwError(
          () =>
            new HttpErrorResponse({
              status: HttpStatusCode.Conflict,
            }),
        ),
      );

      const deleteSpy = vi.spyOn(dbService, 'delete').mockReturnValue(of(void 0));

      vi.spyOn(dbService, 'put').mockReturnValue(throwError(() => new Error('failed')));

      await expect(firstValueFrom(service.handleRequest(offline1))).rejects.toThrow('failed');

      expect(syncDataHandler.handleRefresh).not.toHaveBeenCalled();
      expect(deleteSpy).not.toHaveBeenCalled();
    });
  });
});
