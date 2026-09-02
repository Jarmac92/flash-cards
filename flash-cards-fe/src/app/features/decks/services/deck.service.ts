import { Injectable } from "@angular/core";
import { BehaviorSubject, Observable, tap, map, switchMap, forkJoin, of } from "rxjs";
import { SyncService, DbService, HttpService } from "../../../core/services";
import { DeckCardService } from "../../deck-cards/services/deck-card.service";
import { DeckCard } from "../../deck-cards/models";
import { DeckSync } from "../api";
import { Deck, DeckMapper } from "../models";
import { DeckChildService } from "../../deck-children/services/deck-child.service";
import { DeckChild } from "../../deck-children/models";
import { DeckRequest } from "../api/deck-request.model";

@Injectable({
  providedIn: 'root',
})
export class DeckService {
  private decks = new BehaviorSubject<Deck[]>([]);
  public decks$ = this.decks.asObservable();

  public deckMap = new Map<string, Deck>();

  constructor(
    private sync: SyncService,
    private db: DbService,
    private http: HttpService,
    private deckCardService: DeckCardService,
    private deckChildService: DeckChildService
  ) {}

  refresh(): Observable<void> {
    return this.db.getAll('deck').pipe(
      tap((decks) => {
        this.decks.next(decks);
        this.deckMap = new Map(decks.map((c) => [c.id, c]));
      }),
      map(() => void 0),
    );
  }

  getDeck(deckId: string): Deck | undefined {
    return this.deckMap.get(deckId);
  }

  deckDeleted(deckId: string): boolean {
    return !!this.deckMap.get(deckId)?.deletedAt;
  }

  pull(request: string[]): Observable<void> {
    return this.http.post<DeckSync[]>('deck/pull', request).pipe(
      switchMap((syncs) => {
        const decks = syncs.map((x) => DeckMapper.fromDto(x.deck));
        const deckCards = syncs.flatMap((x) => x.deckCards);
        const deckChildren = syncs.flatMap((x) => x.deckChildren);

        return forkJoin([
          this.db.bulkPut('deck', decks),
          this.db.bulkPut('deckCards', deckCards),
          this.db.bulkPut('deckChildren', deckChildren)
        ]).pipe(
          switchMap(() => {
            const refreshes: Observable<void>[] = [this.refresh()];

            if (deckCards.length) {
              refreshes.push(this.deckCardService.refresh());
            }

            if (deckChildren.length) {
              refreshes.push(this.deckChildService.refresh());
            }

            return forkJoin(refreshes);
          }),
        );
      }),
      map(() => void 0),
    );
  }

  refreshFromSync(deckSync: DeckSync): Observable<void> {
    return this.db.put('deck', DeckMapper.fromDto(deckSync.deck)).pipe(
      switchMap(() =>
        deckSync.deckCards.length
          ? this.editDeckCards(deckSync.deck.id, deckSync.deckCards)
          : of(void 0),
      ),
      switchMap(() =>
        deckSync.deckChildren.length
          ? this.editDeckChildren(deckSync.deck.id, deckSync.deckChildren)
          : of(void 0),
      ),
      switchMap(() =>
        deckSync.sequence !== undefined
          ? this.sync.setCurrentSequence(deckSync.sequence)
          : of(void 0),
      ),
      switchMap(() => {
        const refreshes: Observable<void>[] = [this.refresh()];

        if (deckSync.deckCards.length) {
          refreshes.push(this.deckCardService.refresh());
        }

        if (deckSync.deckChildren.length) {
          refreshes.push(this.deckChildService.refresh());
        }

        return forkJoin(refreshes);
      }),
      map(() => void 0),
    );
  }

  private editDeckCards(deckId: string, deckCards: DeckCard[]): Observable<void> {
    const currentDeckCards = this.deckCardService.getDeckCardsByDeck(deckId);

    return this.db
      .bulkDelete(
        'deckCards',
        currentDeckCards.map((dc) => [dc.deckId, dc.cardId]),
      )
      .pipe(
        switchMap(() => this.db.bulkPut('deckCards', deckCards)),
        map(() => void 0),
      );
  }

  private editDeckChildren(deckId: string, deckChildren: DeckChild[]): Observable<void> {
    const currentDeckChildren = this.deckChildService.getDeckChildrenByParent(deckId);

    return this.db
      .bulkDelete(
        'deckChildren',
        currentDeckChildren.map((dc) => [dc.parentDeckId, dc.childDeckId]),
      )
      .pipe(
        switchMap(() => this.db.bulkPut('deckChildren', deckChildren)),
        map(() => void 0),
      );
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
          refreshes.push(this.deckCardService.refresh());
        }

        if (request.deckChildren.length) {
          refreshes.push(this.deckChildService.refresh());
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
          status: 'Pending',
        }),
      ),
      map(() => void 0),
    );
  }

  edit(request: DeckRequest): Observable<void> {
    return this.db.put('deck', request.deck).pipe(
      switchMap(() =>
        request.deckCards.length
          ? this.editDeckCards(request.deck.id, request.deckCards)
          : of(void 0),
      ),
      switchMap(() =>
        request.deckChildren.length
          ? this.editDeckChildren(request.deck.id, request.deckChildren)
          : of(void 0),
      ),
      switchMap(() => {
        const refreshes: Observable<void>[] = [this.refresh()];

        if (request.deckCards.length) {
          refreshes.push(this.deckCardService.refresh());
        }

        if (request.deckChildren.length) {
          refreshes.push(this.deckChildService.refresh());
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
          status: 'Pending',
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
            ids: decks.map(deck => deck.id),
          },
          createdAt: now,
          status: 'Pending',
        }),
      ),
      map(() => void 0),
    );
  }
}
