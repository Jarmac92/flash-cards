import { inject, Injectable } from '@angular/core';
import { Observable, map, switchMap, forkJoin } from 'rxjs';
import {
  DbService,
  LocalStateService,
  DeckStateService,
} from '../../../core/services';
import { Deck } from '../models';
import { DeckRequest } from '../api/deck-request.model';
import { DeleteItem, getDisplayNames, PendingOfflineRequest } from '../../../core/models';

@Injectable({
  providedIn: 'root',
})
export class DeckService {
  private readonly db = inject(DbService);
  private readonly localState = inject(LocalStateService);
  private readonly deckState = inject(DeckStateService);

  public readonly decks$ = this.localState.decks$;

  getDeck(deckId: string): Deck | undefined {
    return this.localState.getDeck(deckId);
  }

  deckDeleted(deckId: string): boolean {
    return this.localState.deckDeleted(deckId);
  }

  add(request: DeckRequest): Observable<void> {
    const pendingRequest: PendingOfflineRequest = {
      id: crypto.randomUUID().toString(),
      method: 'POST',
      path: 'deck/create',
      payload: request,
      createdAt: new Date(),
      queueStatus: 'Pending',
      displayName: request.deck.name,
      displayOperation: 'Add Deck',
    };

    return this.db
      .transaction(['decks', 'deckCards', 'deckChildren', 'queue'], async (tx) => {
        await tx.add('decks', request.deck);

        if (request.deckCards.length) {
          await tx.bulkAdd('deckCards', request.deckCards);
        }

        if (request.deckChildren.length) {
          await tx.bulkAdd('deckChildren', request.deckChildren);
        }

        await tx.add('queue', pendingRequest);
      });
  }

  edit(request: DeckRequest): Observable<void> {
    const pendingRequest: PendingOfflineRequest = {
      id: crypto.randomUUID().toString(),
      method: 'PATCH',
      path: 'deck/edit',
      payload: request,
      createdAt: new Date(),
      queueStatus: 'Pending',
      displayName: request.deck.name,
      displayOperation: 'Edit Deck',
    };

    return this.db
      .transaction(['decks', 'deckCards', 'deckChildren', 'queue'], async (tx) => {
        await tx.put('decks', request.deck);

        if (request.deckCards.length) {
          await this.deckState.replaceDeckCardsTx(tx, request.deck.id, request.deckCards);
        }

        if (request.deckChildren.length) {
          await this.deckState.replaceDeckChildrenTx(tx, request.deck.id, request.deckChildren);
        }

        await tx.add('queue', pendingRequest);
      });
  }

  delete(decks: Deck[]): Observable<void> {
    const now = new Date();
    const deletedDecks = decks.map((deck) => ({
      ...deck,
      deletedAt: now,
    }));
    const pendingRequest: PendingOfflineRequest = {
      id: crypto.randomUUID(),
      method: 'PATCH',
      path: 'deck/delete',
      payload: {
        items: decks.map((deck) => new DeleteItem(deck.id, deck.version)),
      },
      createdAt: now,
      queueStatus: 'Pending',
      displayName: getDisplayNames(decks.map((deck) => deck.name)),
      displayOperation: 'Delete Deck(s)',
    };

    return this.db
      .transaction(['decks', 'queue'], async (tx) => {
        await tx.bulkPut('decks', deletedDecks);
        await tx.add('queue', pendingRequest);
      });
  }
}
