import { inject, Injectable } from "@angular/core";
import { Observable, map, switchMap, forkJoin, of } from "rxjs";
import { SyncService, DbService, LocalStateService, DeckStateService } from "../../../core/services";
import { Deck } from "../models";
import { DeckRequest } from "../api/deck-request.model";
import { DeleteItem, getDisplayNames } from "../../../core/models";

@Injectable({
  providedIn: 'root',
})
export class DeckService {
  private readonly sync = inject(SyncService);
  private readonly db = inject(DbService);
  private readonly localState = inject(LocalStateService);
  private readonly deckState = inject(DeckStateService)

  public readonly decks$ = this.localState.decks$;

  refresh(): Observable<void> {
    return this.localState.refreshDecks();
  }

  getDeck(deckId: string): Deck | undefined {
    return this.localState.getDeck(deckId);
  }

  deckDeleted(deckId: string): boolean {
    return this.localState.deckDeleted(deckId);
  }

  add(request: DeckRequest): Observable<void> {
    return this.db.add('deck', request.deck).pipe(
      switchMap(() =>
        request.deckCards.length ? this.db.bulkAdd('deckCards', request.deckCards) : of(void 0),
      ),
      switchMap(() =>
        request.deckChildren.length ? this.db.bulkAdd('deckChildren', request.deckChildren) : of(void 0),
      ),
      switchMap(() => {
        const refreshes: Observable<void>[] = [this.refresh()];

        if (request.deckCards.length) {
          refreshes.push(this.localState.refreshDeckCards());
        }

        if (request.deckChildren.length) {
          refreshes.push(this.localState.refreshDeckChildren());
        }

        return forkJoin(refreshes);
      }),
      switchMap(() =>
        this.sync.addToQueue({
          id: crypto.randomUUID().toString(),
          method: 'POST',
          path: 'deck/create',
          payload: request,
          createdAt: new Date(),
          queueStatus: 'Pending',
          displayName: request.deck.name,
          displayOperation: 'Add Deck'
        }),
      ),
      map(() => void 0),
    );
  }

  edit(request: DeckRequest): Observable<void> {
    return this.db.put('deck', request.deck).pipe(
      switchMap(() =>
        request.deckCards.length
          ? this.deckState.replaceDeckCards(request.deck.id, request.deckCards)
          : of(void 0),
      ),
      switchMap(() =>
        request.deckChildren.length
          ? this.deckState.replaceDeckChildren(request.deck.id, request.deckChildren)
          : of(void 0),
      ),
      switchMap(() => {
        const refreshes: Observable<void>[] = [this.refresh()];

        if (request.deckCards.length) {
          refreshes.push(this.localState.refreshDeckCards());
        }

        if (request.deckChildren.length) {
          refreshes.push(this.localState.refreshDeckChildren());
        }

        return forkJoin(refreshes);
      }),
      switchMap(() =>
        this.sync.addToQueue({
          id: crypto.randomUUID().toString(),
          method: 'PATCH',
          path: 'deck/edit',
          payload: request,
          createdAt: new Date(),
          queueStatus: 'Pending',
          displayName: request.deck.name,
          displayOperation: 'Edit Deck'
        }),
      ),
      map(() => void 0),
    );
  }

  delete(decks: Deck[]): Observable<void> {
    const now = new Date();
    const deletedDecks = decks.map(deck => ({
      ...deck,
      deletedAt: now
    }))

    return this.db.bulkPut('deck', deletedDecks).pipe(
      switchMap(() => this.refresh()),
      switchMap(() =>
        this.sync.addToQueue({
          id: crypto.randomUUID(),
          method: 'PATCH',
          path: 'deck/delete',
          payload: {
            items: decks.map(deck => new DeleteItem(deck.id, deck.version)),
          },
          createdAt: now,
          queueStatus: 'Pending',
          displayName: getDisplayNames(decks.map(deck => deck.name)),
          displayOperation: 'Delete Deck(s)'
        }),
      ),
      map(() => void 0),
    );
  }  
}