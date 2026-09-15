import { inject, Injectable } from '@angular/core';
import { DbService, DbTransaction } from './db.service';
import {
  forkJoin,
  map,
  Observable,
  of,
  switchMap,
} from 'rxjs';
import { ApplySyncs, SyncChange } from '../models';
import { LocalStateService } from './local-state.service';
import { DeckSync } from '../../features/decks/api';
import { HttpService } from './http.service';
import { DeckMapper } from '../../features/decks/models';
import { DeckStateService } from './deck-state.service';
import { CardSync, PullCardsRequest } from '../../features/cards/api';
import { FlashCardMapper } from '../../features/cards/models';
import { CardProgressDto, CardProgressMapper } from '../../features/card-progress/models';
import { SyncData } from './sync.service';
import { CardProgressSync } from '../../features/card-progress/api';
import { FullSync } from '../models/responses/full-sync.model';

@Injectable({
  providedIn: 'root',
})
export class SyncDataHandlerService {
  private readonly db = inject(DbService);
  private readonly http = inject(HttpService);
  private readonly localState = inject(LocalStateService);
  private readonly deckState = inject(DeckStateService);

  fullSync(response: FullSync): Observable<void> {
    return this.db
      .transaction(
        ['cards', 'blocks', 'deck', 'deckCards', 'deckChildren', 'progress', 'settings'],
        async (tx) => {
          await tx.clear('cards');
          await tx.clear('blocks');
          await tx.clear('deck');
          await tx.clear('deckCards');
          await tx.clear('deckChildren');
          await tx.clear('progress');

          await tx.bulkAdd(
            'cards',
            response.cards.map((card) => FlashCardMapper.fromDto(card)),
          );
          await tx.bulkAdd('blocks', response.blocks);
          await tx.bulkAdd(
            'deck',
            response.decks.map((deck) => DeckMapper.fromDto(deck)),
          );
          await tx.bulkAdd('deckCards', response.deckCards);
          await tx.bulkAdd('deckChildren', response.deckChildren);
          await tx.bulkAdd(
            'progress',
            response.cardProgresses.map((progress) => CardProgressMapper.fromDto(progress)),
          );

          await tx.put('settings', {
            key: 'sequence',
            value: response.sequence,
          });
        },
      )
      .pipe(
        switchMap(() => this.localState.refresh()),
        map(() => void 0),
      );
  }

  pullChanges(changes: SyncChange[]): Observable<ApplySyncs> {
    const deletes = changes.filter((c) => c.operation === 'Delete');

    const cardIds = changes
      .filter((x) => x.operation !== 'Delete' && x.entityType === 'FlashCard')
      .map((x) => x.guid);

    const deckIds = changes
      .filter((x) => x.operation !== 'Delete' && x.entityType === 'Deck')
      .map((x) => x.guid);

    const progressIds = changes
      .filter((x) => x.operation !== 'Delete' && x.entityType === 'CardProgress')
      .map((x) => x.guid);

    return forkJoin({
      cards: cardIds.length ? this.fetchCards({ ids: cardIds, deckIds: [] }) : of([]),
      decks: deckIds.length ? this.fetchDecks(deckIds) : of([]),
      progress: progressIds.length ? this.fetchProgress(progressIds) : of([]),
    }).pipe(
      map(({ cards, decks, progress }) => ({
        cards,
        decks,
        progress,
        deletes,
      })),
    );
  }

  applyChanges(changes: ApplySyncs, sequence: number): Observable<void> {
    const cards = changes.cards.map((cardSync) => FlashCardMapper.fromDto(cardSync.card));
    const blocks = changes.cards.flatMap((cardSync) => cardSync.blocks);
    const deckCardsFromCards = changes.cards.flatMap((cardSync) => cardSync.deckCards);
    const decks = changes.decks.map((deckSync) => DeckMapper.fromDto(deckSync.deck));
    const deckChildren = changes.decks.flatMap((deckSync) => deckSync.deckChildren);
    const deckCardsFromDecks = changes.decks.flatMap((deckSync) => deckSync.deckCards);
    const progress = changes.progress.map((p) => CardProgressMapper.fromDto(p));
    const deckCards = [...deckCardsFromCards, ...deckCardsFromDecks];

    return this.db.transaction(
      ['cards', 'blocks', 'deck', 'deckCards', 'deckChildren', 'progress', 'settings'],
      async (tx) => {
        for (const change of changes.deletes) {
          await this.handleDelete(tx, change);
        }

        await tx.bulkPut('cards', cards);
        await tx.bulkPut('blocks', blocks);
        await tx.bulkPut('deck', decks);
        await tx.bulkPut('deckCards', deckCards);
        await tx.bulkPut('deckChildren', deckChildren);
        await tx.bulkPut('progress', progress);

        await tx.put('settings', {
          key: 'sequence',
          value: sequence,
        });
      },
    );
  }

  async handleDelete(tx: DbTransaction, change: SyncChange): Promise<void> {
    switch (change.entityType) {
      case 'CardProgress':
        await tx.delete('progress', change.guid);
        break;

      case 'Deck': {
        const deckCardIds = this.localState
          .getDeckCardsByDeck(change.guid)
          .map((dc) => [dc.deckId, dc.cardId] as [string, string]);

        const deckChildIds = this.localState
          .getDeckChildren(change.guid)
          .map((dc) => [dc.parentDeckId, dc.childDeckId] as [string, string]);

        await tx.delete('deck', change.guid);
        await tx.bulkDelete('deckCards', deckCardIds);
        await tx.bulkDelete('deckChildren', deckChildIds);
        break;
      }

      case 'FlashCard': {
        const deckCardIds = this.localState
          .getDeckCardsByCard(change.guid)
          .map((dc) => [dc.deckId, dc.cardId] as [string, string]);

        const blockIds = this.localState.getBlocks(change.guid).map((block) => block.id);

        await tx.delete('cards', change.guid);
        await tx.bulkDelete('deckCards', deckCardIds);
        await tx.bulkDelete('blocks', blockIds);
        break;
      }
    }
  }

  fetchDecks(request: string[]): Observable<DeckSync[]> {
    return this.http.post<DeckSync[]>('deck/pull', request);
  }

  fetchCards(request: PullCardsRequest): Observable<CardSync[]> {
    return this.http.post<CardSync[]>('card/pull', request);
  }

  fetchProgress(request: string[]): Observable<CardProgressDto[]> {
    return this.http.post<CardProgressDto[]>('progress/pull', request);
  }

  handleRefresh(sync: SyncData | SyncData[]): Observable<void> {
    const syncs = Array.isArray(sync) ? sync : [sync];

    if (!syncs.length) {
      return of(void 0);
    }

    if (syncs.every((x): x is DeckSync => 'deck' in x)) {
      return this.refreshDecksFromSync(...syncs);
    }

    if (syncs.every((x): x is CardSync => 'card' in x)) {
      return this.refreshCardsFromSync(...syncs);
    }

    if (syncs.every((x): x is CardProgressSync => 'progresses' in x)) {
      return this.refreshProgressFromSync(...syncs);
    }

    return of(void 0);
  }

  refreshDecksFromSync(...deckSyncs: DeckSync[]): Observable<void> {
    const sequence = this.getLatestSequence(deckSyncs);

    const decks = deckSyncs.map((x) => DeckMapper.fromDto(x.deck));

    return this.db
      .transaction(['deck', 'deckChildren', 'deckCards', 'settings'], async (tx) => {
        await tx.bulkPut('deck', decks);

        for (const deckSync of deckSyncs) {
          await this.deckState.replaceDeckCardsTx(tx, deckSync.deck.id, deckSync.deckCards);
          await this.deckState.replaceDeckChildrenTx(tx, deckSync.deck.id, deckSync.deckChildren);
        }

        if (sequence !== undefined) {
          await tx.put('settings', {
            key: 'sequence',
            value: sequence,
          });
        }
      })
      .pipe(
        switchMap(() =>
          forkJoin([
            this.localState.refreshDecks(),
            this.localState.refreshDeckCards(),
            this.localState.refreshDeckChildren(),
          ]),
        ),
        map(() => void 0),
      );
  }

  refreshCardsFromSync(...cardSyncs: CardSync[]): Observable<void> {
    const sequence = this.getLatestSequence(cardSyncs);

    const cards = cardSyncs.map((x) => FlashCardMapper.fromDto(x.card));

    const blocks = cardSyncs.flatMap((x) => x.blocks);

    return this.db
      .transaction(['cards', 'blocks', 'deckCards', 'settings'], async (tx) => {
        await tx.bulkPut('cards', cards);
        await tx.bulkPut('blocks', blocks);

        for (const cardSync of cardSyncs) {
          await this.deckState.replaceCardDeckCardsTx(tx, cardSync.card.id, cardSync.deckCards);
        }

        if (sequence !== undefined) {
          await tx.put('settings', {
            key: 'sequence',
            value: sequence,
          });
        }
      })
      .pipe(
        switchMap(() =>
          forkJoin([this.localState.refreshCards(), this.localState.refreshDeckCards()]),
        ),
        map(() => void 0),
      );
  }

  refreshProgressFromSync(...progressSyncs: CardProgressSync[]): Observable<void> {
    const sequence = this.getLatestSequence(progressSyncs);

    const progress = progressSyncs.flatMap((sync) =>
      sync.progresses.map((p) => CardProgressMapper.fromDto(p)),
    );

    return this.db
      .transaction(['progress', 'settings'], async (tx) => {
        await tx.bulkPut('progress', progress);

        if (sequence !== undefined) {
          await tx.put('settings', {
            key: 'sequence',
            value: sequence,
          });
        }
      })
      .pipe(
        switchMap(() => this.localState.refreshProgress()),
        map(() => void 0),
      );
  }

  private getLatestSequence(syncs: { sequence?: number }[]): number | undefined {
    const sequences = syncs.map((x) => x.sequence).filter((x): x is number => x !== undefined);

    return sequences.length ? Math.max(...sequences) : undefined;
  }
}
