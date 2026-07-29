import { Injectable } from '@angular/core';
import { BehaviorSubject, map, Observable, tap } from 'rxjs';
import { DbService } from '../../../core/services';
import { DeckCard } from '../models';

@Injectable({
  providedIn: 'root',
})
export class DeckCardService {
  private deckCards = new BehaviorSubject<DeckCard[]>([]);
  public deckCards$ = this.deckCards.asObservable();

  private deckCardByCardMap = new Map<string, DeckCard[]>();
  private deckCardByDeckMap = new Map<string, DeckCard[]>();

  constructor(
    private db: DbService,
  ) {}

  refresh(): Observable<void> {
    return this.db.getAll('deckCards').pipe(
      tap((deckCards) => {
        this.deckCards.next(deckCards);
        this.deckCardByCardMap = this.createDeckCardByCardMap(deckCards);
        this.deckCardByDeckMap = this.createDeckCardByDeckMap(deckCards);
      }),
      map(() => void 0),
    );
  }

  createDeckCardByCardMap(deckCards: DeckCard[]): Map<string, DeckCard[]> {
    const deckCardMap = new Map<string, DeckCard[]>();

    for (let deckCard of deckCards) {
      deckCardMap.get(deckCard.cardId)?.push(deckCard) ??
        deckCardMap.set(deckCard.cardId, [deckCard]);
    }

    return deckCardMap;
  }

  createDeckCardByDeckMap(deckCards: DeckCard[]): Map<string, DeckCard[]> {
    const deckCardMap = new Map<string, DeckCard[]>();

    for (let deckCard of deckCards) {
      deckCardMap.get(deckCard.deckId)?.push(deckCard) ??
        deckCardMap.set(deckCard.deckId, [deckCard]);
    }

    return deckCardMap;
  }

  getDeckCardsByCard(cardId: string): DeckCard[] {
    return this.deckCardByCardMap.get(cardId) ?? [];
  }

  getDeckCardsByDeck(deckId: string): DeckCard[] {
    return this.deckCardByDeckMap.get(deckId) ?? [];
  }

  getLastPosition(deckId: string): number {
    return this.getDeckCardsByDeck(deckId).reduce((max, dc) => Math.max(max, dc.position), -1);
  }
}
