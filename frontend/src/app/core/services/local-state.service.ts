import { inject, Injectable } from '@angular/core';
import { BehaviorSubject, defer, forkJoin, map, Observable, shareReplay, take, tap } from 'rxjs';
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
  private readonly db = inject(DbService);

  readonly cardStates$ = defer(() =>
    this.db.watchAllCombined<FlashCard, CardBlock, 'cards', 'blocks'>('cards', 'blocks'),
  ).pipe(
    shareReplay({
      bufferSize: 1,
      refCount: true,
    }),
  );

  readonly decks$ = defer(() => this.db.watchAll<Deck, 'decks'>('decks')).pipe(
    shareReplay({
      bufferSize: 1,
      refCount: true,
    }),
  );

  readonly deckCards$ = defer(() => this.db.watchAll<DeckCard, 'deckCards'>('deckCards')).pipe(
    shareReplay({
      bufferSize: 1,
      refCount: true,
    }),
  );

  readonly deckChildren$ = defer(() =>
    this.db.watchAll<DeckChild, 'deckChildren'>('deckChildren'),
  ).pipe(
    shareReplay({
      bufferSize: 1,
      refCount: true,
    }),
  );

  readonly progress$ = defer(() => this.db.watchAll<CardProgress, 'progress'>('progress')).pipe(
    shareReplay({
      bufferSize: 1,
      refCount: true,
    }),
  );

  private cardMap = new Map<string, FlashCard>();
  private blockMap = new Map<string, CardBlock[]>();
  private deckMap = new Map<string, Deck>();
  private progressByStudyDeckMap = new Map<string, CardProgress[]>();
  private deckCardByCardMap = new Map<string, DeckCard[]>();
  private deckCardByDeckMap = new Map<string, DeckCard[]>();
  private deckChildrenByParentMap = new Map<string, DeckChild[]>();
  private deckChildrenByChildMap = new Map<string, DeckChild[]>();

  initialize(): Observable<void> {
    this.cardStates$.subscribe(([cards, blocks]) => {
      this.cardMap = new Map(cards.map((c) => [c.id, c]));
      this.blockMap = this.createBlockMap(blocks);
    });

    this.decks$.subscribe((decks) => {
      this.deckMap = new Map(decks.map((c) => [c.id, c]));
    });

    this.deckCards$.subscribe((deckCards) => {
      this.deckCardByCardMap = this.createDeckCardByCardMap(deckCards);
      this.deckCardByDeckMap = this.createDeckCardByDeckMap(deckCards);
    });

    this.deckChildren$.subscribe((deckChildren) => {
      this.deckChildrenByParentMap = this.createDeckChildrenByParentMap(deckChildren);
      this.deckChildrenByChildMap = this.createDeckChildrenByChildMap(deckChildren);
    });

    this.progress$.subscribe((progress) => {
      this.progressByStudyDeckMap = this.createDeckMap(progress);
    });

    return forkJoin([
      this.cardStates$.pipe(take(1)),
      this.decks$.pipe(take(1)),
      this.progress$.pipe(take(1)),
      this.deckCards$.pipe(take(1)),
      this.deckChildren$.pipe(take(1)),
    ]).pipe(map(() => void 0));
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

  private createDeckChildrenByChildMap(deckChildren: DeckChild[]): Map<string, DeckChild[]> {
    const deckChildrenMap = new Map<string, DeckChild[]>();

    for (let deckChild of deckChildren) {
      deckChildrenMap.get(deckChild.childDeckId)?.push(deckChild) ??
        deckChildrenMap.set(deckChild.childDeckId, [deckChild]);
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

  decksAssignedToCard(cardId: string): string[] {
    return this.getDeckCardsByCard(cardId)?.map(dc => this.getDeckName(dc.deckId))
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
    const asParent = this.deckChildrenByParentMap.get(deckId) ?? [];
    const asChild = this.deckChildrenByChildMap.get(deckId) ?? [];

    return [...asParent, ...asChild];
  }

  getCurrentSequence(): Observable<number> {
    return this.db
      .get('settings', 'sequence')
      .pipe(map((setting) => (setting?.value as number) ?? 0));
  }

  setBackendVersion(version: string): Observable<void> {
    return this.db.put('settings', {
      key: 'backend-version',
      value: version,
    });
  }
}
