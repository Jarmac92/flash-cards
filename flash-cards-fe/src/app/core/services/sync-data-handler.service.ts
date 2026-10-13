import { inject, Injectable } from '@angular/core';
import { DbService, DbTransaction } from './db.service';
import { catchError, forkJoin, map, Observable, of, switchMap, tap, throwError } from 'rxjs';
import {
  ApplySyncs,
  ConflictDisplay,
  ConflictDisplayChange,
  ConflictDisplayField,
  ConflictOfflineRequest,
  SyncChange,
} from '../models';
import { LocalStateService } from './local-state.service';
import { DeckSync } from '../../features/decks/api';
import { HttpService } from './http.service';
import { DeckMapper } from '../../features/decks/models';
import { DeckStateService } from './deck-state.service';
import { CardRequest, CardSync, PullCardsRequest } from '../../features/cards/api';
import { CardBlock, FlashCardMapper } from '../../features/cards/models';
import { CardProgressDto, CardProgressMapper } from '../../features/card-progress/models';
import { SyncData } from './sync.service';
import { CardProgressSync, ReviewProgressRequest } from '../../features/card-progress/api';
import { FullSync } from '../models/responses/full-sync.model';
import { DeckRequest } from '../../features/decks/api/deck-request.model';
import { DeckChild } from '../../features/deck-children/models';
import { DeckCard } from '../../features/deck-cards/models';

export type EntityRef = {
  id: string;
  entityType: 'CardProgress' | 'Deck' | 'FlashCard';
};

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
      .map((x) => x.entityId);

    const deckIds = changes
      .filter((x) => x.operation !== 'Delete' && x.entityType === 'Deck')
      .map((x) => x.entityId);

    const progressIds = changes
      .filter((x) => x.operation !== 'Delete' && x.entityType === 'CardProgress')
      .map((x) => x.entityId);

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
          const target = this.syncChangeToEntityRef(change);

          if (target) {
            await this.handleDelete(tx, target);
          }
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

  private syncChangeToEntityRef(change: SyncChange): EntityRef | undefined {
    switch (change.entityType) {
      case 'FlashCard':
      case 'Deck':
      case 'CardProgress':
        return {
          id: change.entityId,
          entityType: change.entityType,
        };
      default:
        return undefined;
    }
  }

  async handleDelete(tx: DbTransaction, target: EntityRef): Promise<void> {
    switch (target.entityType) {
      case 'CardProgress':
        await tx.delete('progress', target.id);
        break;

      case 'Deck': {
        const deckCardIds = this.localState
          .getDeckCardsByDeck(target.id)
          .map((dc) => [dc.deckId, dc.cardId] as [string, string]);

        const deckChildIds = this.localState
          .getDeckChildren(target.id)
          .map((dc) => [dc.parentDeckId, dc.childDeckId] as [string, string]);

        await tx.delete('deck', target.id);
        await tx.bulkDelete('deckCards', deckCardIds);
        await tx.bulkDelete('deckChildren', deckChildIds);
        break;
      }

      case 'FlashCard': {
        const deckCardIds = this.localState
          .getDeckCardsByCard(target.id)
          .map((dc) => [dc.deckId, dc.cardId] as [string, string]);

        const blockIds = this.localState.getBlocks(target.id).map((block) => block.id);

        await tx.delete('cards', target.id);
        await tx.bulkDelete('deckCards', deckCardIds);
        await tx.bulkDelete('blocks', blockIds);
        break;
      }
    }
  }

  fetchDecks(request: string[]): Observable<DeckSync[]> {
    return this.http.post<DeckSync[]>('deck/pull', { ids: request });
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

        if (sequence) {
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

    const blocks = cardSyncs.flatMap((x) => x.blocks ?? []);

    return this.db
      .transaction(['cards', 'blocks', 'deckCards', 'settings'], async (tx) => {
        await tx.bulkPut('cards', cards);
        await tx.bulkPut('blocks', blocks);
        
        for (const cardSync of cardSyncs) {
          await this.deckState.replaceCardDeckCardsTx(tx, cardSync.card.id, cardSync.deckCards);
        }

        if (sequence) {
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

        if (sequence) {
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
    const sequences = syncs.map((x) => x.sequence).filter((x): x is number => x !== null);

    return sequences.length ? Math.max(...sequences) : undefined;
  }

  handleConflict(request: ConflictOfflineRequest): Observable<void> {
    const serverValue = request.error.serverValue;

    if (serverValue != null) {
      return this.handleRefresh(serverValue as SyncData | SyncData[]);
    }

    const target = this.conflictToEntityRef(request);

    return this.db.transaction(
      ['cards', 'blocks', 'deck', 'deckCards', 'deckChildren', 'progress'],
      async (tx) => {
        await this.handleDelete(tx, target);
      },
    );
  }

  private conflictToEntityRef(request: ConflictOfflineRequest): EntityRef {
    switch (request.path) {
      case 'card/edit':
        return {
          entityType: 'FlashCard',
          id: (request.payload as CardRequest).card.id,
        };

      case 'deck/edit':
        return {
          entityType: 'Deck',
          id: (request.payload as DeckRequest).deck.id,
        };

      case 'progress/review':
        return {
          entityType: 'CardProgress',
          id: (request.payload as ReviewProgressRequest).progress.id,
        };

      default:
        throw new Error(`Cannot determine delete target for ${request.path}`);
    }
  }

  buildConflictDisplay(request: ConflictOfflineRequest): ConflictDisplay {
    const serverValue = request.error.serverValue;

    switch (request.path) {
      case 'card/edit': {
        const local = request.payload as CardRequest;

        if (serverValue === null) {
          return {
            message: request.error.detail ?? request.error.title,
            items: [
              {
                item: local.card.name,
                fields: [
                  {
                    label: 'Name',
                    local: local.card.name,
                    server: 'Deleted',
                  },
                ],
                changes: [],
              },
            ],
          };
        }

        const server = serverValue as CardSync;

        const fields: ConflictDisplayField[] = [];

        if (local.card.name !== server.card.name) {
          fields.push({
            label: 'Name',
            local: local.card.name,
            server: server.card.name,
          });
        }

        fields.push(...this.getCardBlockDifferences(local.blocks, server.blocks));

        return {
          items: [
            {
              item: local.card.name,
              fields,
              changes: [],
            },
          ],
        };
      }

      case 'progress/review': {
        const local = (request.payload as ReviewProgressRequest).progress;

        const server = (serverValue as CardProgressSync).progresses[0];

        return {
          items: [
            {
              item: request.displayName,
              fields: [
                {
                  label: 'Next review',
                  local: this.formatDate(local.nextReview),
                  server: this.formatDate(server.nextReview),
                },
                {
                  label: 'Interval',
                  local: `${local.interval} ${local.intervalUnit}`,
                  server: `${server.interval} ${server.intervalUnit}`,
                },
                {
                  label: 'Reviews',
                  local: String(local.reviewCount),
                  server: String(server.reviewCount),
                },
              ],
              changes: [],
            },
          ],
        };
      }

      case 'deck/edit': {
        const local = request.payload as DeckRequest;

        if (serverValue === null) {
          return {
            message: request.error.detail ?? request.error.title,
            items: [
              {
                item: local.deck.name,
                fields: [
                  {
                    label: 'Name',
                    local: local.deck.name,
                    server: 'Deleted',
                  },
                ],
                changes: [],
              },
            ],
          };
        }

        const server = serverValue as DeckSync;

        return {
          items: [
            {
              item: local.deck.name,

              fields: [
                {
                  label: 'Name',
                  local: local.deck.name,
                  server: server.deck.name,
                },
              ],

              changes: [
                this.getDeckCardDifferences(local.deckCards, server.deckCards),
                this.getDeckChildDifferences(local.deckChildren, server.deckChildren),
              ].filter((x) => x.local.length > 0 || x.server.length > 0),
            },
          ],
        };
      }

      case 'card/delete': {
        const serverCards = serverValue as CardSync[];

        return {
          items: serverCards.map((server) => ({
            item: server.card.name,
            fields: [
              {
                label: 'Name',
                local: 'Deleted',
                server: server.card.name,
              },
            ],
            changes: [],
          })),
        };
      }

      case 'deck/delete': {
        const serverDecks = serverValue as DeckSync[];

        return {
          items: serverDecks.map((server) => ({
            item: server.deck.name,
            fields: [
              {
                label: 'Name',
                local: 'Deleted',
                server: server.deck.name,
              },
            ],
            changes: [],
          })),
        };
      }

      default: {
        throw new Error('An error has occured while displaying conflict.');
      }
    }
  }

  private getDeckCardDifferences(local: DeckCard[], server: DeckCard[]): ConflictDisplayChange {
    const localIds = new Set(local.map((x) => x.cardId));
    const serverIds = new Set(server.map((x) => x.cardId));

    return {
      label: 'Cards',
      local: local
        .filter((x) => !serverIds.has(x.cardId))
        .map((x) => this.localState.getCardName(x.cardId)),
      server: server
        .filter((x) => !localIds.has(x.cardId))
        .map((x) => this.localState.getCardName(x.cardId)),
    };
  }

  private getDeckChildDifferences(local: DeckChild[], server: DeckChild[]): ConflictDisplayChange {
    const localIds = new Set(local.map((x) => x.childDeckId));
    const serverIds = new Set(server.map((x) => x.childDeckId));

    return {
      label: 'Child decks',
      local: local
        .filter((x) => !serverIds.has(x.childDeckId))
        .map((x) => this.localState.getDeckName(x.childDeckId)),
      server: server
        .filter((x) => !localIds.has(x.childDeckId))
        .map((x) => this.localState.getDeckName(x.childDeckId)),
    };
  }

  private getCardBlockDifferences(local: CardBlock[], server: CardBlock[]): ConflictDisplayField[] {
    const serverMap = new Map(server.filter((x) => x.type === 'Text').map((x) => [x.id, x]));

    const fields: ConflictDisplayField[] = [];

    for (const localBlock of local.filter((x) => x.type === 'Text')) {
      const serverBlock = serverMap.get(localBlock.id);

      if (!serverBlock) {
        fields.push({
          label: this.getBlockLabel(localBlock),
          local: localBlock.textValue ?? '',
          server: 'Deleted',
        });

        continue;
      }

      if (localBlock.textValue !== serverBlock.textValue) {
        fields.push({
          label: this.getBlockLabel(localBlock),
          local: localBlock.textValue ?? '',
          server: serverBlock.textValue ?? '',
        });
      }

      serverMap.delete(localBlock.id);
    }

    for (const serverBlock of serverMap.values()) {
      fields.push({
        label: this.getBlockLabel(serverBlock),
        local: 'Deleted',
        server: serverBlock.textValue ?? '',
      });
    }

    return fields;
  }

  private formatDate(value: Date | string): string {
    return new Date(value).toLocaleString();
  }

  private getBlockLabel(block: CardBlock): string {
    return block.side === 'Front' ? 'Front' : 'Back';
  }
}
