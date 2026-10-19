import { inject, Injectable } from '@angular/core';
import { LocalStateService } from '../../../core/services';
import { DeckCard } from '../models';

@Injectable({
  providedIn: 'root',
})
export class DeckCardService {
  private readonly localState = inject(LocalStateService);

  public readonly deckCards$ = this.localState.deckCards$;

  getDeckCardsByCard(cardId: string): DeckCard[] {
    return this.localState.getDeckCardsByCard(cardId);
  }

  getDeckCardsByDeck(deckId: string): DeckCard[] {
    return this.localState.getDeckCardsByDeck(deckId);
  }

  getLastPosition(deckId: string): number {
    return this.localState.getLastPosition(deckId);
  }
}
