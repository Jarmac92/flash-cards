import { Injectable } from "@angular/core";
import { BehaviorSubject, Observable, forkJoin, tap, map, switchMap, of } from "rxjs";
import { SyncService, DbService, HttpService } from "../../../core/services";
import { DeckCardService } from "../../deck-cards/services/deck-card.service";
import { DeckCard } from "../../deck-cards/models";
import { PullCardsRequest, CardSync, CardRequest } from "../api";
import { FlashCard, CardBlock, FlashCardMapper } from "../models";

@Injectable({
  providedIn: 'root',
})
export class CardService {
  private cards = new BehaviorSubject<FlashCard[]>([]);
  public cards$ = this.cards.asObservable();

  private blocks = new BehaviorSubject<CardBlock[]>([]);
  public blocks$ = this.blocks.asObservable();

  private cardMap = new Map<string, FlashCard>();
  private blockMap = new Map<string, CardBlock[]>();

  constructor(
    private sync: SyncService,
    private db: DbService,
    private http: HttpService,
    private deckCardService: DeckCardService,
  ) {}

  refresh(): Observable<void> {
    return forkJoin({
      cards: this.db.getAll('cards'),
      blocks: this.db.getAll('blocks'),
    }).pipe(
      tap(({ cards, blocks }) => {
        this.cards.next(cards);
        this.blocks.next(blocks);
        this.cardMap = new Map(cards.map((c) => [c.id, c]));
        this.blockMap = this.createBlockMap(blocks);
      }),
      map(() => void 0),
    );
  }

  createBlockMap(blocks: CardBlock[]): Map<string, CardBlock[]> {
    const blockMap = new Map<string, CardBlock[]>();

    for (let block of blocks) {
      blockMap.get(block.cardId)?.push(block) ?? blockMap.set(block.cardId, [block]);
    }

    return blockMap;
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

  getName(cardId: string): string {
    return this.cardMap.get(cardId)?.name ?? 'Unknown Card';
  }

  pull(request: PullCardsRequest): Observable<void> {
    return this.http.post<CardSync[]>('card/pull', request).pipe(
      switchMap((syncs) => {
        const cards = syncs.map((x) => FlashCardMapper.fromDto(x.card));
        const blocks = syncs.flatMap((x) => x.blocks);
        const deckCards = syncs.flatMap((x) => x.deckCards);

        return forkJoin([
          this.db.bulkPut('cards', cards),
          this.db.bulkPut('blocks', blocks),
          this.db.bulkPut('deckCards', deckCards),
        ]).pipe(
          switchMap(() => {
            const refreshes: Observable<void>[] = [this.refresh()];

            if (deckCards.length) {
              refreshes.push(this.deckCardService.refresh());
            }

            return forkJoin(refreshes);
          }),
        );
      }),
      map(() => void 0),
    );
  }

  refreshFromSync(cardSync: CardSync): Observable<void> {
    return this.db.put('cards', FlashCardMapper.fromDto(cardSync.card)).pipe(
      switchMap(() => this.db.bulkPut('blocks', cardSync.blocks)),
      switchMap(() =>
        cardSync.deckCards.length
          ? this.editDeckCards(cardSync.card.id, cardSync.deckCards)
          : of(void 0),
      ),
      switchMap(() =>
        cardSync.sequence !== undefined
          ? this.sync.setCurrentSequence(cardSync.sequence)
          : of(void 0),
      ),
      switchMap(() => {
        const refreshes: Observable<void>[] = [this.refresh()];

        if (cardSync.deckCards.length) {
          refreshes.push(this.deckCardService.refresh());
        }

        return forkJoin(refreshes);
      }),
      map(() => void 0),
    );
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
          refreshes.push(this.deckCardService.refresh());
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
          status: 'Pending',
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
          ? this.editDeckCards(request.card.id, request.deckCards)
          : of(void 0),
      ),
      switchMap(() => {
        const refreshes: Observable<void>[] = [this.refresh()];

        if (request.deckCards.length) {
          refreshes.push(this.deckCardService.refresh());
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
          status: 'Pending',
        }),
      ),
      map(() => void 0),
    );
  }

  editDeckCards(cardId: string, deckCards: DeckCard[]): Observable<void> {
    const currentDeckCards = this.deckCardService.getDeckCardsByCard(cardId);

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
            ids: cards.map(card => card.id),
          },
          createdAt: now,
          status: 'Pending',
        }),
      ),
      map(() => void 0),
    );
  }
}
