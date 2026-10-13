import { Component, computed, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogClose,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle,
} from '@angular/material/dialog';
import { ConflictOfflineRequest, DeleteItem, PendingOfflineRequest } from '../../../core/models';
import { MatRadioModule } from '@angular/material/radio';
import { FormsModule } from '@angular/forms';
import { SyncDataHandlerService, SyncService } from '../../../core/services';
import { switchMap, tap } from 'rxjs';
import { CardRequest, CardSync } from '../../../features/cards/api';
import { DeckSync } from '../../../features/decks/api';
import { DeckRequest } from '../../../features/decks/api/deck-request.model';
import { CardProgressSync, ReviewProgressRequest } from '../../../features/card-progress/api';
import { MatCardModule } from '@angular/material/card';

type ConflictChoice = 'server' | 'local';

@Component({
  selector: 'app-conflict-resolve-dialog',
  imports: [
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    MatButtonModule,
    MatRadioModule,
    FormsModule,
    MatCardModule,
  ],
  templateUrl: './conflict-resolve-dialog.html',
  styleUrl: './conflict-resolve-dialog.scss',
})
export class ConflictResolveDialog {
  private readonly dialogRef = inject(MatDialogRef);
  private readonly sync = inject(SyncService);
  private readonly syncDataHandler = inject(SyncDataHandlerService);

  data = inject<{
    request: ConflictOfflineRequest;
  }>(MAT_DIALOG_DATA);

  selectedValue = signal<ConflictChoice>('server');
  display = computed(() => this.syncDataHandler.buildConflictDisplay(this.data.request));

  resolve(): void {
    switch (this.selectedValue()) {
      case 'server':
        this.resolveServer();
        break;

      case 'local':
        this.resolveLocal();
        break;
    }
  }

  resolveLocal(): void {
    const payload = structuredClone(this.data.request.payload);
    const serverValue = this.data.request.error.serverValue;
    let path = this.data.request.path;

    switch (this.data.request.path) {
      case 'card/edit': {
        const serverCard = serverValue as CardSync | null;

        if (!serverCard) {
          throw new Error('Conflict did not contain server card.');
        }

        (payload as CardRequest).card.version = serverCard.card.version;

        if (serverCard.card.deletedAt) {
          path = 'card/restore';
        }

        break;
      }
      case 'card/delete': {
        const cardMap = new Map<string, number>(
          (serverValue as CardSync[]).map((c) => [c.card.id, c.card.version]),
        );

        for (const item of payload as DeleteItem[]) {
          const version = cardMap.get(item.id);

          if (version !== undefined) {
            item.version = version;
          }
        }
        break;
      }
      case 'deck/edit': {
        const serverDeck = serverValue as DeckSync | null;

        if (!serverDeck) {
          throw new Error('Conflict did not contain server deck.');
        }

        (payload as DeckRequest).deck.version = serverDeck.deck.version;

        if (serverDeck.deck.deletedAt) {
          path = 'deck/restore';
        }

        break;
      }
      case 'deck/delete': {
        const versions = new Map(
          (serverValue as DeckSync[]).map((x) => [x.deck.id, x.deck.version]),
        );

        for (const item of payload as DeleteItem[]) {
          const version = versions.get(item.id);

          if (version !== undefined) {
            item.version = version;
          }
        }

        break;
      }
      case 'progress/review': {
        const serverProgress = (serverValue as CardProgressSync).progresses[0];

        if (!serverProgress) {
          throw new Error('Conflict did not contain server progress.');
        }

        (payload as ReviewProgressRequest).progress.version = serverProgress.version;

        break;
      }
      default:
        throw new Error('Invalid offline request.');
    }

    const pendingReq: PendingOfflineRequest = {
      id: this.data.request.id,
      method: this.data.request.method,
      createdAt: this.data.request.createdAt,
      displayName: this.data.request.displayName,
      displayOperation: this.data.request.displayOperation,
      path: path,
      payload: payload,
      queueStatus: 'Pending',
    };

    this.dialogRef.close(pendingReq);
  }

  resolveServer(): void {
    this.syncDataHandler
      .handleConflict(this.data.request)
      .pipe(switchMap(() => this.sync.deleteFromQueue(this.data.request)))
      .subscribe({
        next: () => this.dialogRef.close(),
        error: (err) => {
          throw new Error('An unexpected error occurred while handling conflict.');
        },
      });
  }
}
