import { TestBed } from '@angular/core/testing';
import { SyncService } from './sync.service';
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
import { OfflineRequest, SyncChangeDto, SyncChangeMapper } from '../models';
import { Mock } from 'vitest';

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

  beforeEach(() => {
    dbService = {
      get: vi.fn(),
      put: vi.fn(),
      add: vi.fn(),
      delete: vi.fn(),
      getAll: vi.fn(),
    };

    TestBed.configureTestingModule({
      providers: [
        SyncService,
        { provide: DbService, useValue: dbService },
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
      vi.spyOn(service, 'getCurrentSequence').mockReturnValue(of(5));
      vi.spyOn(httpService, 'post').mockReturnValue(of({ syncNeeded: true }));
      vi.spyOn(service, 'getChanges').mockReturnValue(of(void 0));
      vi.spyOn(service, 'syncQueue').mockReturnValue(of(void 0));

      await firstValueFrom(service.runSync());

      expect(service.getCurrentSequence).toHaveBeenCalled();
      expect(httpService.post).toHaveBeenCalledWith('sync/health', {
        currentSequence: 5,
      });
      expect(service.getChanges).toHaveBeenCalled();
      expect(service.syncQueue).toHaveBeenCalled();
    });

    it('should skip getChanges when sync is not needed', async () => {
      vi.spyOn(service, 'getCurrentSequence').mockReturnValue(of(5));
      vi.spyOn(httpService, 'post').mockReturnValue(of({ syncNeeded: false }));
      vi.spyOn(service, 'getChanges').mockReturnValue(of(void 0));
      vi.spyOn(service, 'syncQueue').mockReturnValue(of(void 0));

      await firstValueFrom(service.runSync());

      expect(service.getChanges).not.toHaveBeenCalled();
      expect(service.syncQueue).toHaveBeenCalled();
    });

    it('should not sync queue if health check fails', async () => {
      vi.spyOn(service, 'getCurrentSequence').mockReturnValue(of(5));
      vi.spyOn(httpService, 'post').mockReturnValue(throwError(() => new Error('failed')));
      vi.spyOn(service, 'syncQueue').mockReturnValue(of(void 0));

      await expect(firstValueFrom(service.runSync())).rejects.toThrow('failed');

      expect(service.syncQueue).not.toHaveBeenCalled();
    });
  });

  describe('getCurrentSequence', () => {
    it('should return stored sequence', async () => {
      vi.spyOn(dbService, 'get').mockReturnValue(of({ key: 'sequence', value: 5 }));

      const result = await firstValueFrom(service.getCurrentSequence());

      expect(result).toBe(5);
    });

    it('should return 0 when sequence is missing', async () => {
      vi.spyOn(dbService, 'get').mockReturnValue(of(undefined));

      const result = await firstValueFrom(service.getCurrentSequence());

      expect(result).toBe(0);
    });
  });

  describe('setCurrentSequence', () => {
    it('should set sequence', async () => {
      const putSpy = vi.spyOn(dbService, 'put').mockReturnValue(of(void 0));

      await firstValueFrom(service.setCurrentSequence(5));

      expect(putSpy).toHaveBeenCalledWith('settings', {
        key: 'sequence',
        value: 5,
      });
    });
  });

  describe('getChanges', () => {
    it('should run handleSyncUpdate after post', async () => {
      const response = { needFullSync: false, changes: [] };

      vi.spyOn(service, 'getCurrentSequence').mockReturnValue(of(5));
      vi.spyOn(httpService, 'post').mockReturnValue(of(response));

      const handleSpy = vi.spyOn(service, 'handleSyncUpdate').mockReturnValue(of(void 0));

      await firstValueFrom(service.getChanges());

      expect(httpService.post).toHaveBeenCalledWith('sync/changes', {
        currentSequence: 5,
      });

      expect(handleSpy).toHaveBeenCalledWith(response);
    });

    it('should not run handleSyncUpdate after post failure', async () => {
      vi.spyOn(service, 'getCurrentSequence').mockReturnValue(of(5));
      vi.spyOn(httpService, 'post').mockReturnValue(throwError(() => new Error('failed')));

      const handleSpy = vi.spyOn(service, 'handleSyncUpdate').mockReturnValue(of(void 0));

      await expect(firstValueFrom(service.getChanges())).rejects.toThrow('failed');

      expect(handleSpy).not.toHaveBeenCalled();
    });
  });

  describe('handleSyncUpdate', () => {
    it('should call for a full sync if needed', async () => {
      const response = { needFullSync: true, changes: [] };

      const fullSyncSpy = vi.spyOn(service, 'fullSync').mockReturnValue(of(void 0));

      await firstValueFrom(service.handleSyncUpdate(response));

      expect(fullSyncSpy).toHaveBeenCalled();
    });

    it('should return without processing when no changes are present', async () => {
      const response = { needFullSync: false, changes: [] };

      const deleteSpy = vi.spyOn(service, 'handleDelete');
      const pullSpy = vi.spyOn(service, 'handlePull');
      const setSequenceSpy = vi.spyOn(service, 'setCurrentSequence');

      const result = await firstValueFrom(service.handleSyncUpdate(response));

      expect(result).toBeUndefined();
      expect(deleteSpy).not.toHaveBeenCalled();
      expect(pullSpy).not.toHaveBeenCalled();
      expect(setSequenceSpy).not.toHaveBeenCalled();
    });

    it('should call handleDelete for delete changes and update sequence', async () => {
      const deleteChange: SyncChangeDto = {
        sequence: 7,
        entityType: 'FlashCard',
        guid: '123',
        operation: 'Delete',
        changedAt: '2025-01-01T00:00:00.000Z',
      };
      const response = { needFullSync: false, changes: [deleteChange] };

      const deleteSpy = vi.spyOn(service, 'handleDelete').mockReturnValue(of(void 0));
      const setSequenceSpy = vi.spyOn(service, 'setCurrentSequence').mockReturnValue(of(void 0));

      await firstValueFrom(service.handleSyncUpdate(response));

      expect(deleteSpy).toHaveBeenCalled();
      expect(setSequenceSpy).toHaveBeenCalledWith(7);
    });

    it('should call handlePull if create/update operations present in changes', async () => {
      const createChange: SyncChangeDto = {
        sequence: 8,
        entityType: 'FlashCard',
        guid: '456',
        operation: 'Create',
        changedAt: '2025-01-01T00:00:00.000Z',
      };
      const updateChange: SyncChangeDto = {
        sequence: 9,
        entityType: 'FlashCard',
        guid: '789',
        operation: 'Update',
        changedAt: '2025-01-01T00:00:00.000Z',
      };
      const response = { needFullSync: false, changes: [createChange, updateChange] };

      const pullSpy = vi.spyOn(service, 'handlePull').mockReturnValue(of(void 0));
      const setSequenceSpy = vi.spyOn(service, 'setCurrentSequence').mockReturnValue(of(void 0));

      await firstValueFrom(service.handleSyncUpdate(response));

      expect(pullSpy).toHaveBeenCalledTimes(2);
      expect(setSequenceSpy).toHaveBeenCalledWith(9);
    });

    it('should stop and not update sequence if handling a change fails', async () => {
      const change: SyncChangeDto = {
        sequence: 8,
        entityType: 'FlashCard',
        guid: '456',
        operation: 'Create',
        changedAt: '2025-01-01T00:00:00.000Z',
      };

      const response = { needFullSync: false, changes: [change] };

      vi.spyOn(service, 'handlePull').mockReturnValue(throwError(() => new Error('failed')));

      const setSequenceSpy = vi.spyOn(service, 'setCurrentSequence').mockReturnValue(of(void 0));

      await expect(firstValueFrom(service.handleSyncUpdate(response))).rejects.toThrow('failed');

      expect(setSequenceSpy).not.toHaveBeenCalled();
    });

    it('should call handlePull/handleDelete in order', async () => {
      const createChange: SyncChangeDto = {
        sequence: 8,
        entityType: 'FlashCard',
        guid: '456',
        operation: 'Create',
        changedAt: '2025-01-01T00:00:00.000Z',
      };
      const deleteChange: SyncChangeDto = {
        sequence: 9,
        entityType: 'FlashCard',
        guid: '789',
        operation: 'Delete',
        changedAt: '2025-01-01T00:00:00.000Z',
      };
      const updateChange: SyncChangeDto = {
        sequence: 10,
        entityType: 'FlashCard',
        guid: '123',
        operation: 'Update',
        changedAt: '2025-01-01T00:00:00.000Z',
      };
      const response = { needFullSync: false, changes: [deleteChange, createChange, updateChange] };

      const pullSpy = vi.spyOn(service, 'handlePull').mockReturnValue(of(void 0));
      const deleteSpy = vi.spyOn(service, 'handleDelete').mockReturnValue(of(void 0));
      const setSequenceSpy = vi.spyOn(service, 'setCurrentSequence').mockReturnValue(of(void 0));

      await firstValueFrom(service.handleSyncUpdate(response));

      expect(pullSpy.mock.invocationCallOrder[0]).toBeLessThan(
        deleteSpy.mock.invocationCallOrder[0],
      );
      expect(deleteSpy.mock.invocationCallOrder[0]).toBeLessThan(
        pullSpy.mock.invocationCallOrder[1],
      );
      expect(pullSpy.mock.invocationCallOrder[1]).toBeLessThan(
        setSequenceSpy.mock.invocationCallOrder[0],
      );
      expect(pullSpy.mock.calls[0][0].sequence).toBe(createChange.sequence);
      expect(deleteSpy.mock.calls[0][0].sequence).toBe(deleteChange.sequence);
      expect(pullSpy.mock.calls[1][0].sequence).toBe(updateChange.sequence);
      expect(deleteSpy).toHaveBeenCalledTimes(1);
      expect(pullSpy).toHaveBeenCalledTimes(2);
      expect(setSequenceSpy).toHaveBeenCalledWith(10);
    });

    it('should not advance sequence if a change fails after one succeeds', async () => {
      const createChange: SyncChangeDto = {
        sequence: 8,
        entityType: 'FlashCard',
        guid: '456',
        operation: 'Delete',
        changedAt: '2025-01-01T00:00:00.000Z',
      };
      const updateChange: SyncChangeDto = {
        sequence: 9,
        entityType: 'FlashCard',
        guid: '789',
        operation: 'Update',
        changedAt: '2025-01-01T00:00:00.000Z',
      };
      const response = { needFullSync: false, changes: [createChange, updateChange] };

      vi.spyOn(service, 'handlePull').mockReturnValue(throwError(() => new Error('failed')));
      vi.spyOn(service, 'handleDelete').mockReturnValue(of(void 0));
      const setSequenceSpy = vi.spyOn(service, 'setCurrentSequence').mockReturnValue(of(void 0));

      await expect(firstValueFrom(service.handleSyncUpdate(response))).rejects.toThrow('failed');

      expect(setSequenceSpy).not.toHaveBeenCalled();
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
    it('should remove request from queue on success', async () => {
      const offline1: OfflineRequest = {
        id: '1',
        method: 'POST',
        path: 'mock/path',
        payload: {},
        createdAt: new Date('2026-01-02T00:00:00Z'),
        status: 'Pending',
      };

      vi.spyOn(httpService, 'request').mockReturnValue(of(new HttpResponse({ status: 200 })));

      const deleteSpy = vi.spyOn(dbService, 'delete').mockReturnValue(of(void 0));
      const putSpy = vi.spyOn(dbService, 'put').mockReturnValue(of(void 0));

      await firstValueFrom(service.handleRequest(offline1));

      expect(httpService.request).toHaveBeenCalledWith(
        offline1.method,
        offline1.path,
        offline1.payload,
      );
      expect(deleteSpy).toHaveBeenCalledWith('queue', offline1.id);
      expect(putSpy).not.toHaveBeenCalled();
    });

    it('should update request status to Conflict on conflict error', async () => {
      const offline1: OfflineRequest = {
        id: '1',
        method: 'POST',
        path: 'mock/path',
        payload: {},
        createdAt: new Date('2026-01-02T00:00:00Z'),
        status: 'Pending',
      };

      vi.spyOn(httpService, 'request').mockReturnValue(
        throwError(() => new HttpErrorResponse({ status: HttpStatusCode.Conflict })),
      );

      const deleteSpy = vi.spyOn(dbService, 'delete').mockReturnValue(of(void 0));
      const putSpy = vi.spyOn(dbService, 'put').mockReturnValue(of(void 0));

      await firstValueFrom(service.handleRequest(offline1));

      expect(deleteSpy).not.toHaveBeenCalled();
      expect(putSpy).toHaveBeenCalledWith('queue', { ...offline1, status: 'Conflict' });
    });

    it('should update request from queue on fail', async () => {
      const offline1: OfflineRequest = {
        id: '1',
        method: 'POST',
        path: 'mock/path',
        payload: {},
        createdAt: new Date('2026-01-02T00:00:00Z'),
        status: 'Pending',
      };

      vi.spyOn(httpService, 'request').mockReturnValue(
        throwError(() => new HttpErrorResponse({ status: HttpStatusCode.BadRequest })),
      );

      const deleteSpy = vi.spyOn(dbService, 'delete').mockReturnValue(of(void 0));
      const putSpy = vi.spyOn(dbService, 'put').mockReturnValue(of(void 0));

      await firstValueFrom(service.handleRequest(offline1));

      expect(deleteSpy).not.toHaveBeenCalled();
      expect(putSpy).toHaveBeenCalledWith('queue', { ...offline1, status: 'Failed' });
    });

    it('should mark request as Failed if http succeeds but db delete fails', async () => {
      const offline1: OfflineRequest = {
        id: '1',
        method: 'POST',
        path: 'mock/path',
        payload: {},
        createdAt: new Date('2026-01-02T00:00:00Z'),
        status: 'Pending',
      };

      vi.spyOn(httpService, 'request').mockReturnValue(of(new HttpResponse({ status: 200 })));

      vi.spyOn(dbService, 'delete').mockReturnValue(throwError(() => new Error('failed')));

      vi.spyOn(dbService, 'put').mockReturnValue(of(void 0));

      await firstValueFrom(service.handleRequest(offline1));

      expect(dbService.put).toHaveBeenCalledWith('queue', {
        ...offline1,
        status: 'Failed',
      });
    });

    it('should throw error if http returns error and db returns error', async () => {
      const offline1: OfflineRequest = {
        id: '1',
        method: 'POST',
        path: 'mock/path',
        payload: {},
        createdAt: new Date('2026-01-02T00:00:00Z'),
        status: 'Pending',
      };

      vi.spyOn(httpService, 'request').mockReturnValue(
        throwError(() => new HttpErrorResponse({ status: HttpStatusCode.Conflict })),
      );

      const deleteSpy = vi.spyOn(dbService, 'delete').mockReturnValue(of(void 0));
      vi.spyOn(dbService, 'put').mockReturnValue(throwError(() => new Error('failed')));

      await expect(firstValueFrom(service.handleRequest(offline1))).rejects.toThrow('failed');

      expect(deleteSpy).not.toHaveBeenCalled();
    });
  });
});
