import { Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';
import { SyncService } from '../../core/services';
import { ConflictOfflineRequest, OfflineRequest, PendingOfflineRequest } from '../../core/models';
import { MatDialog, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { ConflictResolveDialog } from '../../shared/dialogs/conflict-resolve-dialog/conflict-resolve-dialog';
import { WarningDialog } from '../../shared/dialogs/warning-dialog/warning-dialog';
import { filter, finalize, switchMap, tap } from 'rxjs';
import { AsyncPipe } from '@angular/common';
import { ToastService } from '../../core/services/toast.service';

@Component({
  selector: 'app-sync',
  imports: [MatTableModule, MatButtonModule, MatIconModule, MatDialogModule, AsyncPipe],
  templateUrl: './sync.html',
  styleUrl: './sync.scss',
})
export class Sync {
  private readonly sync = inject(SyncService);
  private readonly toast = inject(ToastService);

  private dialog = inject(MatDialog);
  private dialogRef: MatDialogRef<ConflictResolveDialog> | MatDialogRef<WarningDialog> | null =
    null;

  readonly queue$ = this.sync.queue$;
  readonly syncing$ = this.sync.isSyncing$;

  readonly displayedColumns: string[] = [
    'name',
    'operation',
    'status',
    'error/conflict',
    'buttons',
  ];

  ngOnDestroy(): void {
    this.dialogRef?.close();
  }

  resolveConflict(request: ConflictOfflineRequest): void {
    this.dialogRef = this.dialog.open(ConflictResolveDialog, {
      data: {
        request: request,
      },
    });

    this.dialogRef
      .afterClosed()
      .pipe(
        filter((result): result is PendingOfflineRequest => !!result),
        switchMap((result) => this.sync.updateQueue(result).pipe(
          tap(() => this.toast.success('Conflict resolved successfully.'))
        )),
        finalize(() => (this.dialogRef = null)),
      )
      .subscribe();
  }

  fullSync(): void {
    this.sync.manualFullSync().pipe(tap(() => this.toast.success('Data synced successfully.'))).subscribe();
  }

  removeWarning(request: OfflineRequest): void {
    this.dialogRef = this.dialog.open(WarningDialog, {
      data: {
        question:
          'Are you sure you want to remove this operation? This can lead to data being out of sync with the server.',
        title: 'Remove Operation',
      },
    });

    this.dialogRef
      .afterClosed()
      .pipe(
        filter(Boolean),
        switchMap(() => this.sync.deleteFromQueue(request).pipe(
          tap(() => this.toast.success('Operation removed successfully.'))
        )),
        finalize(() => (this.dialogRef = null)),
      )
      .subscribe();
  }
}
