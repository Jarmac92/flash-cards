import { ComponentFixture, TestBed } from '@angular/core/testing';

import { Sync } from './sync';
import { createMockSyncService } from '../../../test/mocks';
import { of, Subject } from 'rxjs';
import { SyncService } from '../../core/services';
import { MatDialog } from '@angular/material/dialog';
import { ConflictResolveDialog } from '../../shared/dialogs/conflict-resolve-dialog/conflict-resolve-dialog';
import { WarningDialog } from '../../shared/dialogs/warning-dialog/warning-dialog';
import { PendingOfflineRequest } from '../../core/models';
import { createConflictRequest, createPendingRequest } from '../../../test/factories';
import { createDialog, createDialogRef } from '../../../test/components';

describe('Sync', () => {
  let component: Sync;
  let fixture: ComponentFixture<Sync>;

  let syncService: ReturnType<typeof createMockSyncService>;

  let dialog: ReturnType<typeof createDialog>;

  beforeEach(async () => {
    syncService = createMockSyncService([], false);
    dialog = createDialog();

    await TestBed.configureTestingModule({
      imports: [Sync],
    })
      .overrideComponent(Sync, {
        set: {
          template: '',
          providers: [
            {
              provide: SyncService,
              useValue: syncService,
            },
            {
              provide: MatDialog,
              useValue: dialog,
            },
          ],
        },
      })
      .compileComponents();

    fixture = TestBed.createComponent(Sync);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
  it('should expose the queue from the sync service', () => {
    const request = createPendingRequest();

    syncService = createMockSyncService([request], false, {
      manualFullSync: vi.fn(() => of(void 0)),
      addToQueue: vi.fn(() => of(void 0)),
      deleteFromQueue: vi.fn(() => of(void 0)),
    });

    TestBed.resetTestingModule();
  });

  it('should start a manual full sync', () => {
    component.fullSync();

    expect(syncService.manualFullSync).toHaveBeenCalledTimes(1);
  });

  describe('resolveConflict', () => {
    it('should open the conflict resolve dialog with the request', () => {
      const request = createConflictRequest();

      dialog.open.mockReturnValue(createDialogRef(undefined));

      component.resolveConflict(request);

      expect(dialog.open).toHaveBeenCalledWith(ConflictResolveDialog, {
        data: {
          request,
        },
      });
    });

    it('should add the resolved request back to the queue', () => {
      const request = createConflictRequest();
      const resolvedRequest = createPendingRequest();

      dialog.open.mockReturnValue(createDialogRef(resolvedRequest));

      component.resolveConflict(request);

      expect(syncService.updateQueue).toHaveBeenCalledWith(resolvedRequest);
    });

    it('should not add anything to the queue when cancelled', () => {
      const request = createConflictRequest();
      const dialogRef = createDialogRef(undefined);

      dialog.open.mockReturnValue(dialogRef);

      component.resolveConflict(request);

      expect(syncService.addToQueue).not.toHaveBeenCalled();
    });
  });

  describe('removeWarning', () => {
    it('should open the warning dialog', () => {
      const request = createPendingRequest();

      const dialogRef = createDialogRef(of(false));

      dialog.open.mockReturnValue(dialogRef);

      component.removeWarning(request);

      expect(dialog.open).toHaveBeenCalledWith(WarningDialog, {
        data: {
          question:
            'Are you sure you want to remove this operation? This can lead to data being out of sync with the server.',
          title: 'Remove Operation',
        },
      });
    });

    it('should remove the request when confirmed', () => {
      const request = createPendingRequest();

      const dialogRef = createDialogRef(of(true));

      dialog.open.mockReturnValue(dialogRef);

      component.removeWarning(request);

      expect(syncService.deleteFromQueue).toHaveBeenCalledWith(request);
    });

    it('should not remove the request when cancelled', () => {
      const request = createPendingRequest();

      const dialogRef = createDialogRef(false);

      dialog.open.mockReturnValue(dialogRef);

      component.removeWarning(request);

      expect(syncService.deleteFromQueue).not.toHaveBeenCalled();
    });
  });

  describe('ngOnDestroy', () => {
    it('should close an active dialog', () => {
      const request = createConflictRequest();

      const afterClosed$ = new Subject<PendingOfflineRequest | undefined>();

      const dialogRef = {
        afterClosed: vi.fn(() => afterClosed$.asObservable()),
        close: vi.fn(),
      };

      dialog.open.mockReturnValue(dialogRef);

      component.resolveConflict(request);

      component.ngOnDestroy();

      expect(dialogRef.close).toHaveBeenCalledTimes(1);
    });

    it('should not throw if there is no active dialog', () => {
      expect(() => component.ngOnDestroy()).not.toThrow();
    });
  });
});
