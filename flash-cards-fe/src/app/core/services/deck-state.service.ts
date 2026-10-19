import { inject, Injectable } from '@angular/core';
import { DbTransaction } from './db.service';
import { LocalStateService } from './local-state.service';
import { DeckCard } from '../../features/deck-cards/models';
import { DeckChild } from '../../features/deck-children/models';

@Injectable({
  providedIn: 'root',
})
export class DeckStateService {
  private readonly localState = inject(LocalStateService);

  async replaceDeckCardsTx(
    tx: DbTransaction,
    deckId: string,
    deckCards: DeckCard[],
  ): Promise<void> {
    const currentDeckCards = this.localState.getDeckCardsByDeck(deckId);

    await tx.bulkDelete(
      'deckCards',
      currentDeckCards.map((dc) => [dc.deckId, dc.cardId] as [string, string]),
    );

    await tx.bulkPut('deckCards', deckCards);
  }

  async replaceCardDeckCardsTx(
    tx: DbTransaction,
    cardId: string,
    deckCards: DeckCard[],
  ): Promise<void> {
    const currentDeckCards = this.localState.getDeckCardsByCard(cardId);

    await tx.bulkDelete(
      'deckCards',
      currentDeckCards.map((dc) => [dc.deckId, dc.cardId] as [string, string]),
    );

    await tx.bulkPut('deckCards', deckCards);
  }

  async replaceDeckChildrenTx(
    tx: DbTransaction,
    deckId: string,
    deckChildren: DeckChild[],
  ): Promise<void> {
    const currentDeckChildren = this.localState.getDeckChildrenByParent(deckId);

    await tx.bulkDelete(
      'deckChildren',
      currentDeckChildren.map((dc) => [dc.parentDeckId, dc.childDeckId] as [string, string]),
    );

    await tx.bulkPut('deckChildren', deckChildren);
  }
}
