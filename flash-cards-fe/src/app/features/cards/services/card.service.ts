import { inject, Injectable } from "@angular/core";
import { Observable, forkJoin, map, switchMap, of } from "rxjs";
import { SyncService, DbService, LocalStateService, DeckStateService } from "../../../core/services";
import { CardRequest } from "../api";
import { FlashCard, CardBlock } from "../models";
import { DeleteItem, getDisplayNames } from "../../../core/models";

@Injectable({
  providedIn: 'root',
})
export class CardService {
  private readonly sync = inject(SyncService);
  private readonly db = inject(DbService);
  private readonly localState = inject(LocalStateService);
  private readonly deckState = inject(DeckStateService);

  public readonly cards$ = this.localState.cards$;
  public readonly blocks$ = this.localState.blocks$;

  refresh(): Observable<void> {
    return this.localState.refreshCards();
  }

  getCard(cardId: string): FlashCard | undefined {
    return this.localState.getCard(cardId);
  }

  getBlocks(cardId: string): CardBlock[] {
    return this.localState.getBlocks(cardId);
  }

  cardDeleted(cardId: string): boolean {
    return this.localState.cardDeleted(cardId);
  }

  getName(cardId: string): string {
    return this.localState.getCardName(cardId);
  }

  add(request: CardRequest): Observable<void> {
    return this.db.add('cards', request.card).pipe(
      switchMap(() => this.db.bulkAdd('blocks', request.blocks)),
      switchMap(() =>
        request.deckCards.length ? this.db.bulkAdd('deckCards', request.deckCards) : of(void 0),
      ),
      switchMap(() => {
        const refreshes: Observable<void>[] = [this.refresh()];

        if (request.deckCards.length) {
          refreshes.push(this.localState.refreshDeckCards());
        }

        return forkJoin(refreshes);
      }),
      switchMap(() =>
        this.sync.addToQueue({
          id: crypto.randomUUID().toString(),
          method: 'POST',
          path: 'card/create',
          payload: request,
          createdAt: new Date(),
          queueStatus: 'Pending',
          displayName: request.card.name,
          displayOperation: 'Add Card'
        }),
      ),
      map(() => void 0),
    );
  }

  edit(request: CardRequest) : Observable<void> {
    return this.db.put('cards', request.card).pipe(
      switchMap(() => this.db.bulkPut('blocks', request.blocks)),
      switchMap(() =>
        request.deckCards.length
          ? this.deckState.replaceCardDeckCards(request.card.id, request.deckCards)
          : of(void 0),
      ),
      switchMap(() => {
        const refreshes: Observable<void>[] = [this.refresh()];

        if (request.deckCards.length) {
          refreshes.push(this.localState.refreshDeckCards());
        }

        return forkJoin(refreshes);
      }),
      switchMap(() =>
        this.sync.addToQueue({
          id: crypto.randomUUID().toString(),
          method: 'PATCH',
          path: 'card/edit',
          payload: request,
          createdAt: new Date(),
          queueStatus: 'Pending',
          displayName: request.card.name,
          displayOperation: 'Edit Card'
        }),
      ),
      map(() => void 0),
    );
  }

  delete(cards: FlashCard[]) {
    const now = new Date();
    const deletedCards: FlashCard[] = cards.map(card => ({
      ...card,
      deletedAt: now
    }))
    
    return this.db.bulkPut('cards', deletedCards).pipe(
      switchMap(() => this.refresh()),
      switchMap(() =>
        this.sync.addToQueue({
          id: crypto.randomUUID(),
          method: 'PATCH',
          path: 'card/delete',
          payload: {
            items: cards.map(card => new DeleteItem(card.id, card.version)),
          },
          createdAt: now,
          queueStatus: 'Pending',
          displayName: getDisplayNames(cards.map(card => card.name)),
          displayOperation: 'Delete Card(s)'
        }),
      ),
      map(() => void 0),
    );
  }
}