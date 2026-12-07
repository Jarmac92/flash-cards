import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { DbService, LocalStateService, DeckStateService } from '../../../core/services';
import { CardRequest } from '../api';
import { FlashCard, CardBlock } from '../models';
import { DeleteItem, getDisplayNames, PendingOfflineRequest } from '../../../core/models';

@Injectable({
  providedIn: 'root',
})
export class CardService {
  private readonly db = inject(DbService);
  private readonly localState = inject(LocalStateService);
  private readonly deckState = inject(DeckStateService);

  public readonly cardStates$ = this.localState.cardStates$;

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

  decksAssignedToCard(cardId: string) : string[] {
    return this.localState.decksAssignedToCard(cardId);
  }

  add(request: CardRequest): Observable<void> {
    const queueRequest: PendingOfflineRequest = {
      id: crypto.randomUUID().toString(),
      method: 'POST',
      path: 'card/create',
      payload: request,
      createdAt: new Date(),
      queueStatus: 'Pending',
      displayName: request.card.name,
      displayOperation: 'Add Card',
    };

    return this.db.transaction(['cards', 'blocks', 'deckCards', 'queue'], async (tx) => {
      await tx.add('cards', request.card);
      await tx.bulkAdd('blocks', request.blocks);

      if (request.deckCards.length) {
        await tx.bulkAdd('deckCards', request.deckCards);
      }

      await tx.add('queue', queueRequest);
    });
  }

  edit(request: CardRequest): Observable<void> {
    const pendingRequest: PendingOfflineRequest = {
      id: crypto.randomUUID().toString(),
      method: 'PATCH',
      path: 'card/edit',
      payload: request,
      createdAt: new Date(),
      queueStatus: 'Pending',
      displayName: request.card.name,
      displayOperation: 'Edit Card',
    };

    return this.db.transaction(['cards', 'blocks', 'deckCards', 'queue'], async (tx) => {
      await tx.put('cards', request.card);
      await tx.bulkPut('blocks', request.blocks);

      if (request.deckCards.length) {
        await this.deckState.replaceCardDeckCardsTx(tx, request.card.id, request.deckCards);
      }

      await tx.add('queue', pendingRequest);
    });
  }

  delete(cards: FlashCard[]) {
    const now = new Date();
    const deletedCards: FlashCard[] = cards.map((card) => ({
      ...card,
      deletedAt: now,
    }));
    const pendingRequest: PendingOfflineRequest = {
      id: crypto.randomUUID(),
      method: 'PATCH',
      path: 'card/delete',
      payload: {
        items: cards.map((card) => new DeleteItem(card.id, card.version)),
      },
      createdAt: now,
      queueStatus: 'Pending',
      displayName: getDisplayNames(cards.map((card) => card.name)),
      displayOperation: 'Delete Card(s)',
    };

    return this.db.transaction(['cards', 'queue'], async (tx) => {
      await tx.bulkPut('cards', deletedCards);
      await tx.add('queue', pendingRequest);
    });
  }
}
