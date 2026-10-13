import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ConflictResolveDialog } from './conflict-resolve-dialog';
import { createMockSyncDataHandlerService, createMockSyncService } from '../../../../test/mocks';
import { ConflictOfflineRequest, DeleteItem, PendingOfflineRequest } from '../../../core/models';
import {
  createCard,
  createCardRequest,
  createCardSync,
  createConflictRequest,
  createDeckRequest,
  createReviewProgressRequest,
} from '../../../../test/factories';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SyncDataHandlerService, SyncService } from '../../../core/services';
import { CardRequest, CardSync } from '../../../features/cards/api';
import { DeckRequest } from '../../../features/decks/api/deck-request.model';
import { ReviewProgressRequest } from '../../../features/card-progress/api';
import { DeckSync } from '../../../features/decks/api';

describe('ConflictResolveDialog', () => {
  let dialogRef: {
    close: ReturnType<typeof vi.fn>;
  };

  let sync: ReturnType<typeof createMockSyncService>;
  let syncDataHandler: ReturnType<typeof createMockSyncDataHandlerService>;

  let dialogData: {
    request: ConflictOfflineRequest;
  };

  function createComponent(): ConflictResolveDialog {
    return TestBed.runInInjectionContext(() => new ConflictResolveDialog());
  }

  beforeEach(() => {
    dialogRef = {
      close: vi.fn(),
    };

    sync = createMockSyncService();
    syncDataHandler = createMockSyncDataHandlerService();

    dialogData = {
      request: createConflictRequest(),
    };

    TestBed.configureTestingModule({
      providers: [
        {
          provide: MatDialogRef,
          useValue: dialogRef,
        },
        {
          provide: SyncService,
          useValue: sync,
        },
        {
          provide: SyncDataHandlerService,
          useValue: syncDataHandler,
        },
        {
          provide: MAT_DIALOG_DATA,
          useValue: dialogData,
        },
      ],
    });
  });

  describe('display', () => {
    it('should build the conflict display from the request', () => {
      const component = createComponent();

      component.display();

      expect(syncDataHandler.buildConflictDisplay).toHaveBeenCalledWith(dialogData.request);
    });
  });

  describe('resolve', () => {
    it('should default to the server choice', () => {
      const component = createComponent();

      expect(component.selectedValue()).toBe('server');
    });

    it('should resolve using the server when server is selected', () => {
      const component = createComponent();

      const serverSpy = vi.spyOn(component, 'resolveServer').mockImplementation(() => {});

      const localSpy = vi.spyOn(component, 'resolveLocal').mockImplementation(() => {});

      component.selectedValue.set('server');

      component.resolve();

      expect(serverSpy).toHaveBeenCalledTimes(1);
      expect(localSpy).not.toHaveBeenCalled();
    });

    it('should resolve using the local value when local is selected', () => {
      const component = createComponent();

      const serverSpy = vi.spyOn(component, 'resolveServer').mockImplementation(() => {});

      const localSpy = vi.spyOn(component, 'resolveLocal').mockImplementation(() => {});

      component.selectedValue.set('local');

      component.resolve();

      expect(localSpy).toHaveBeenCalledTimes(1);
      expect(serverSpy).not.toHaveBeenCalled();
    });
  });

  describe('resolveLocal', () => {
    it('should update the card version when resolving card/edit locally', () => {
      const payload = createCardRequest();

      dialogData.request = createConflictRequest({
        path: 'card/edit',
        payload,
        error: {
          title: 'Conflict',
          status: 409,
          serverValue: {
            card: {
              id: 'card-1',
              version: 10,
            },
          },
        },
      });

      const component = createComponent();

      component.resolveLocal();

      expect(dialogRef.close).toHaveBeenCalledTimes(1);

      const result = dialogRef.close.mock.calls[0][0] as PendingOfflineRequest;

      expect(result.path).toBe('card/edit');

      expect((result.payload as CardRequest).card.version).toBe(10);
    });

    it('should use card/restore when the server card was deleted', () => {
      dialogData.request = createConflictRequest({
        path: 'card/edit',
        payload: {
          card: {
            id: 'card-1',
            name: 'Local Card',
            version: 6
          }
        },
        error: {
          title: 'Conflict',
          status: 409,
          serverValue: {
            card: {
              id: 'card-1',
              version: 7,
              deletedAt: new Date().toISOString()
            },
            blocks: [],
            deckCards: []
          },
        },
      });

      const component = createComponent();

      component.resolveLocal();

      const result = dialogRef.close.mock.calls[0][0] as PendingOfflineRequest;

      expect(result.path).toBe('card/restore');
      expect((result.payload as CardRequest).card.version).toBe(7);
    });

    it('should update matching card versions for card/delete', () => {
      const payload: DeleteItem[] = [
        {
          id: 'card-1',
          version: 1,
        },
        {
          id: 'card-2',
          version: 2,
        },
        {
          id: 'card-3',
          version: 3,
        },
      ];

      dialogData.request = createConflictRequest({
        path: 'card/delete',
        method: 'DELETE',
        payload,
        error: {
          title: 'Conflict',
          status: 409,
          serverValue: [
            {
              card: {
                id: 'card-1',
                version: 10,
              },
            },
            {
              card: {
                id: 'card-2',
                version: 20,
              },
            },
          ],
        },
      });

      const component = createComponent();

      component.resolveLocal();

      const result = dialogRef.close.mock.calls[0][0] as PendingOfflineRequest;

      const resultPayload = result.payload as DeleteItem[];

      expect(resultPayload).toEqual([
        {
          id: 'card-1',
          version: 10,
        },
        {
          id: 'card-2',
          version: 20,
        },
        {
          id: 'card-3',
          version: 3,
        },
      ]);
    });

    it('should update the deck version when resolving deck/edit locally', () => {
      const payload = createDeckRequest();

      dialogData.request = createConflictRequest({
        path: 'deck/edit',
        payload,
        error: {
          title: 'Conflict',
          status: 409,
          serverValue: {
            deck: {
              id: 'deck-1',
              version: 15,
            },
          },
        },
      });

      const component = createComponent();

      component.resolveLocal();

      const result = dialogRef.close.mock.calls[0][0] as PendingOfflineRequest;

      expect(result.path).toBe('deck/edit');

      expect((result.payload as DeckRequest).deck.version).toBe(15);
    });

    it('should use deck/restore when the server deck was deleted', () => {
      dialogData.request = createConflictRequest({
        path: 'deck/edit',
        payload: {
          deck: {
            id: 'deck-1',
            name: 'Local Deck',
            version: 4,
          },
        },
        error: {
          title: 'Conflict',
          status: 409,
          serverValue: {
            deck: {
              id: 'deck-1',
              name: 'Server Deck',
              version: 5,
              deletedAt: new Date().toISOString(),
            },
            deckCards: [],
            deckChildren: [],
          },
        },
      });

      const component = createComponent();

      component.resolveLocal();

      const result = dialogRef.close.mock.calls[0][0] as PendingOfflineRequest;

      expect(result.path).toBe('deck/restore');
      expect((result.payload as DeckRequest).deck.version).toBe(5);
    });

    it('should update matching deck versions for deck/delete', () => {
      const payload: DeleteItem[] = [
        {
          id: 'deck-1',
          version: 1,
        },
        {
          id: 'deck-2',
          version: 2,
        },
        {
          id: 'deck-3',
          version: 3,
        },
      ];

      dialogData.request = createConflictRequest({
        path: 'deck/delete',
        method: 'DELETE',
        payload,
        error: {
          title: 'Conflict',
          status: 409,
          serverValue: [
            {
              deck: {
                id: 'deck-1',
                version: 11,
              },
            },
            {
              deck: {
                id: 'deck-2',
                version: 22,
              },
            },
          ],
        },
      });

      const component = createComponent();

      component.resolveLocal();

      const result = dialogRef.close.mock.calls[0][0] as PendingOfflineRequest;

      expect(result.payload).toEqual([
        {
          id: 'deck-1',
          version: 11,
        },
        {
          id: 'deck-2',
          version: 22,
        },
        {
          id: 'deck-3',
          version: 3,
        },
      ]);
    });

    it('should update the progress version for progress/review', () => {
      const payload = createReviewProgressRequest();

      dialogData.request = createConflictRequest({
        path: 'progress/review',
        method: 'POST',
        payload,
        error: {
          title: 'Conflict',
          status: 409,
          serverValue: {
            progresses: [
              {
                id: 'progress-1',
                cardId: 'card-1',
                version: 20,
              },
            ],
          },
        },
      });

      const component = createComponent();

      component.resolveLocal();

      const result = dialogRef.close.mock.calls[0][0] as PendingOfflineRequest;

      expect((result.payload as ReviewProgressRequest).progress.version).toBe(20);
    });

    it('should throw when progress conflict does not contain server progress', () => {
      dialogData.request = createConflictRequest({
        path: 'progress/review',
        method: 'POST',
        payload: {
          progress: {
            id: 'progress-1',
            version: 2,
          },
        } as ReviewProgressRequest,
        error: {
          title: 'Conflict',
          status: 409,
          serverValue: {
            progresses: [],
          },
        },
      });

      const component = createComponent();

      expect(() => component.resolveLocal()).toThrow('Conflict did not contain server progress.');

      expect(dialogRef.close).not.toHaveBeenCalled();
    });

    it('should throw for an unsupported request path', () => {
      dialogData.request = createConflictRequest({
        path: 'invalid/path',
      });

      const component = createComponent();

      expect(() => component.resolveLocal()).toThrow('Invalid offline request.');

      expect(dialogRef.close).not.toHaveBeenCalled();
    });

    it('should create a Pending request using the original request metadata', () => {
      const createdAt = new Date('2026-09-30T15:00:00Z');

      dialogData.request = createConflictRequest({
        id: 'conflict-123',
        method: 'PUT',
        createdAt,
        displayName: 'My Card',
        displayOperation: 'Edit Card',
        payload: createCardRequest(),
        error: {
          serverValue: createCardSync(),
          title: 'Conflict',
          status: 409,
        },
      });

      const component = createComponent();

      component.resolveLocal();

      expect(dialogRef.close).toHaveBeenCalledWith(
        expect.objectContaining({
          id: 'conflict-123',
          method: 'PUT',
          createdAt,
          displayName: 'My Card',
          displayOperation: 'Edit Card',
          path: 'card/edit',
          queueStatus: 'Pending',
        }),
      );
    });

    it('should clone the payload instead of modifying the conflict request payload', () => {
      const payload = {
        card: {
          id: 'card-1',
          name: 'Local Card',
          version: 2,
        },
      } as CardRequest;

      dialogData.request = createConflictRequest({
        path: 'card/edit',
        payload,
        error: {
          title: 'Conflict',
          status: 409,
          serverValue: {
            card: {
              id: 'card-1',
              version: 99,
            },
          },
        },
      });

      const component = createComponent();

      component.resolveLocal();

      const result = dialogRef.close.mock.calls[0][0] as PendingOfflineRequest;

      expect(result.payload).not.toBe(payload);

      expect((result.payload as CardRequest).card.version).toBe(99);

      expect(payload.card.version).toBe(2);
    });
  });

  describe('resolveServer', () => {
    it('should handle the conflict, remove it from the queue, and close the dialog', () => {
      const component = createComponent();

      component.resolveServer();

      expect(syncDataHandler.handleConflict).toHaveBeenCalledWith(dialogData.request);

      expect(sync.deleteFromQueue).toHaveBeenCalledWith(dialogData.request);

      expect(dialogRef.close).toHaveBeenCalledTimes(1);
      expect(dialogRef.close).toHaveBeenCalledWith();
    });

    it('should delete from the queue only after the conflict has been handled', () => {
      const component = createComponent();

      component.resolveServer();

      expect(syncDataHandler.handleConflict.mock.invocationCallOrder[0]).toBeLessThan(
        sync.deleteFromQueue.mock.invocationCallOrder[0],
      );
    });
  });
});
