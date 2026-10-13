import { Injectable } from '@angular/core';
import { BehaviorSubject, forkJoin, map, Observable, tap } from 'rxjs';
import { CardBlock, FlashCard } from '../../features/cards/models';
import { Deck } from '../../features/decks/models';
import { DeckCard } from '../../features/deck-cards/models';
import { DeckChild } from '../../features/deck-children/models';
import { CardProgress, DeckContext } from '../../features/card-progress/models';
import { DbService } from './db.service';

@Injectable({
  providedIn: 'root',
})
export class LocalStateService {
  private readonly cards = new BehaviorSubject<FlashCard[]>([]);
  private readonly blocks = new BehaviorSubject<CardBlock[]>([]);
  private readonly decks = new BehaviorSubject<Deck[]>([]);
  private readonly deckCards = new BehaviorSubject<DeckCard[]>([]);
  private readonly deckChildren = new BehaviorSubject<DeckChild[]>([]);
  private readonly progress = new BehaviorSubject<CardProgress[]>([]);

  public readonly cards$ = this.cards.asObservable();
  public readonly blocks$ = this.blocks.asObservable();
  public readonly decks$ = this.decks.asObservable();
  public readonly deckCards$ = this.deckCards.asObservable();
  public readonly deckChildren$ = this.deckChildren.asObservable();
  public readonly progress$ = this.progress.asObservable();

  private cardMap = new Map<string, FlashCard>();
  private blockMap = new Map<string, CardBlock[]>();
  private deckMap = new Map<string, Deck>();
  private progressByStudyDeckMap = new Map<string, CardProgress[]>();
  private deckCardByCardMap = new Map<string, DeckCard[]>();
  private deckCardByDeckMap = new Map<string, DeckCard[]>();
  private deckChildrenByParentMap = new Map<string, DeckChild[]>();

  constructor(private db: DbService) {}

  refresh(): Observable<void> {
    return forkJoin([
      this.refreshCards(),
      this.refreshDecks(),
      this.refreshProgress(),
      this.refreshDeckCards(),
      this.refreshDeckChildren(),
    ]).pipe(map(() => void 0));
  }

  refreshCards(): Observable<void> {
    return forkJoin({
      cards: this.db.getAll('cards'),
      blocks: this.db.getAll('blocks'),
    }).pipe(
      tap(({ cards, blocks }) => {
        this.cardMap = new Map(cards.map((c) => [c.id, c]));
        this.blockMap = this.createBlockMap(blocks);

        this.cards.next(cards);
        this.blocks.next(blocks);
      }),
      map(() => void 0),
    );
  }

  refreshDecks(): Observable<void> {
    return this.db.getAll('deck').pipe(
      tap((decks) => {
        this.deckMap = new Map(decks.map((c) => [c.id, c]));
        this.decks.next(decks);
      }),
      map(() => void 0),
    );
  }

  refreshProgress(): Observable<void> {
    return this.db.getAll('progress').pipe(
      tap((progress) => {
        this.progressByStudyDeckMap = this.createDeckMap(progress);
        this.progress.next(progress);
      }),
      map(() => void 0),
    );
  }

  refreshDeckCards(): Observable<void> {
    return this.db.getAll('deckCards').pipe(
      tap((deckCards) => {
        this.deckCardByCardMap = this.createDeckCardByCardMap(deckCards);
        this.deckCardByDeckMap = this.createDeckCardByDeckMap(deckCards);
        this.deckCards.next(deckCards);
      }),
      map(() => void 0),
    );
  }

  refreshDeckChildren(): Observable<void> {
    return this.db.getAll('deckChildren').pipe(
      tap((deckChildren) => {
        this.deckChildrenByParentMap = this.createDeckChildrenByParentMap(deckChildren);
        this.deckChildren.next(deckChildren);
      }),
      map(() => void 0),
    );
  }

  private createBlockMap(blocks: CardBlock[]): Map<string, CardBlock[]> {
    const blockMap = new Map<string, CardBlock[]>();

    for (let block of blocks) {
      blockMap.get(block.cardId)?.push(block) ?? blockMap.set(block.cardId, [block]);
    }

    return blockMap;
  }

  private createDeckMap(progress: CardProgress[]): Map<string, CardProgress[]> {
    const progressMap = new Map<string, CardProgress[]>();

    for (let prog of progress) {
      const key = this.getStudyKey(prog.deckId, prog.deckListId);

      progressMap.get(key)?.push(prog) ?? progressMap.set(key, [prog]);
    }

    return progressMap;
  }

  private createDeckCardByCardMap(deckCards: DeckCard[]): Map<string, DeckCard[]> {
    const deckCardMap = new Map<string, DeckCard[]>();

    for (let deckCard of deckCards) {
      deckCardMap.get(deckCard.cardId)?.push(deckCard) ??
        deckCardMap.set(deckCard.cardId, [deckCard]);
    }

    return deckCardMap;
  }

  private createDeckCardByDeckMap(deckCards: DeckCard[]): Map<string, DeckCard[]> {
    const deckCardMap = new Map<string, DeckCard[]>();

    for (let deckCard of deckCards) {
      deckCardMap.get(deckCard.deckId)?.push(deckCard) ??
        deckCardMap.set(deckCard.deckId, [deckCard]);
    }

    return deckCardMap;
  }

  private createDeckChildrenByParentMap(deckChildren: DeckChild[]): Map<string, DeckChild[]> {
    const deckChildrenMap = new Map<string, DeckChild[]>();

    for (let deckChild of deckChildren) {
      deckChildrenMap.get(deckChild.parentDeckId)?.push(deckChild) ??
        deckChildrenMap.set(deckChild.parentDeckId, [deckChild]);
    }

    return deckChildrenMap;
  }

  private getStudyKey(deckId: string, deckListId: string): string {
    return `${deckId}:${deckListId}`;
  }

  getCard(cardId: string): FlashCard | undefined {
    return this.cardMap.get(cardId);
  }

  getBlocks(cardId: string): CardBlock[] {
    return this.blockMap.get(cardId) ?? [];
  }

  cardDeleted(cardId: string): boolean {
    return !!this.cardMap.get(cardId)?.deletedAt;
  }

  getCardName(cardId: string): string {
    return this.cardMap.get(cardId)?.name ?? 'Unknown Card';
  }

  getDeck(deckId: string): Deck | undefined {
    return this.deckMap.get(deckId);
  }

  getDeckName(deckId: string): string {
    return this.deckMap.get(deckId)?.name ?? 'Unknown Deck';
  }

  deckDeleted(deckId: string): boolean {
    return !!this.deckMap.get(deckId)?.deletedAt;
  }

  getDeckProgress(
    deckId: string,
    deckListId: string = DeckContext.DeckOnly,
  ): CardProgress[] | undefined {
    const key = this.getStudyKey(deckId, deckListId);

    return this.progressByStudyDeckMap.get(key);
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

  getDeckChildrenByParent(deckId: string): DeckChild[] {
    return this.deckChildrenByParentMap.get(deckId) ?? [];
  }

  getDeckChildren(deckId: string): DeckChild[] {
    return this.deckChildren.value.filter(
      (dc) => dc.parentDeckId === deckId || dc.childDeckId === deckId,
    );
  }

  setCurrentSequence(sequence: number): Observable<void> {
    return this.db.put('settings', { key: 'sequence', value: sequence });
  }

  getCurrentSequence(): Observable<number> {
    return this.db
      .get('settings', 'sequence')
      .pipe(map((setting) => (setting?.value as number) ?? 0));
  }
}
