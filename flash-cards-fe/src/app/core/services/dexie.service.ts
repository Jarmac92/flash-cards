import { Injectable } from '@angular/core';
import { DbService, DbTransaction } from './db.service';
import { Dexie, liveQuery, Table } from 'dexie';
import { from, Observable, map } from 'rxjs';
import { DbKey, DbTables, StoreName } from '../types';

@Injectable({
  providedIn: 'root',
})
export class DexieService extends DbService {
  db: Dexie | undefined;
  version = 1;

  constructor() {
    super();
  }

  async createDB(): Promise<void> {
    if (this.db) {
      return;
    }

    //Workaround for a Dexie/Playwright fake-clock Date issue
    //Disable the liveQuery cache to avoid Date object corruption
    this.db = new Dexie('FlashCardsDB', {
      cache: 'disabled'
    });

    this.db.version(this.version).stores({
      cards: '&id',
      blocks: '&id, cardId',
      progress: '&id, cardId, deckId, deckListId',
      deckCards: '[deckId+cardId], deckId, cardId, difficulty',
      deckChildren: '[parentDeckId+childDeckId], parentDeckId, childDeckId',
      decks: '&id, type',
      settings: '&key',
      queue: '&id',
      images: '&id, mimeType',
    });

    await this.db.open();
  }

  get<K extends StoreName>(storeName: K, key: DbKey): Observable<DbTables[K] | undefined> {
    if (!this.db) {
      throw new Error('DB not initialized.');
    }
    return from(this.db.table(storeName).get(key));
  }

  bulkGet<K extends StoreName>(
    storeName: K,
    keys: DbKey[],
  ): Observable<(DbTables[K] | undefined)[]> {
    if (!this.db) {
      throw new Error('DB not initialized.');
    }

    return from(this.db.table(storeName).bulkGet(keys));
  }

  getAll<K extends StoreName>(storeName: K): Observable<DbTables[K][]> {
    if (!this.db) {
      throw new Error('DB not initialized.');
    }

    return from(this.db.table(storeName).toArray());
  }

  add<K extends StoreName>(storeName: K, item: DbTables[K]): Observable<void> {
    if (!this.db) {
      throw new Error('DB not initialized.');
    }
    return from(this.db.table(storeName).add(item)).pipe(map(() => void 0));
  }

  bulkAdd<K extends StoreName>(storeName: K, items: DbTables[K][]): Observable<void> {
    if (!this.db) {
      throw new Error('DB not initialized.');
    }

    return from(this.db.table(storeName).bulkAdd(items)).pipe(map(() => void 0));
  }

  put<K extends StoreName>(storeName: K, item: DbTables[K]): Observable<void> {
    if (!this.db) {
      throw new Error('DB not initialized.');
    }
    return from(this.db.table(storeName).put(item)).pipe(map(() => void 0));
  }

  bulkPut<K extends StoreName>(storeName: K, items: DbTables[K][]): Observable<void> {
    if (!this.db) {
      throw new Error('DB not initialized.');
    }

    return from(this.db.table(storeName).bulkPut(items)).pipe(map(() => void 0));
  }

  delete<K extends StoreName>(storeName: K, key: DbKey): Observable<void> {
    if (!this.db) {
      throw new Error('DB not initialized.');
    }
    return from(this.db.table(storeName).delete(key)).pipe(map(() => void 0));
  }

  bulkDelete<K extends StoreName>(storeName: K, keys: DbKey[]): Observable<void> {
    if (!this.db) {
      throw new Error('DB not initialized.');
    }

    return from(this.db.table(storeName).bulkDelete(keys)).pipe(map(() => void 0));
  }

  transaction<T>(
    storeNames: StoreName[],
    operation: (tx: DbTransaction) => Promise<T>,
  ): Observable<T> {
    if (!this.db) {
      throw new Error('DB not initialized.');
    }

    const db = this.db;
    const tables = storeNames.map((storeName) => db.table(storeName));

    return from(
      db.transaction('rw', tables, (dexieTx) =>
        operation({
          clear: <K extends StoreName>(storeName: K) => dexieTx.table(storeName).clear(),

          add: <K extends StoreName>(storeName: K, item: DbTables[K]) =>
            dexieTx
              .table(storeName)
              .add(item)
              .then(() => void 0),

          bulkAdd: <K extends StoreName>(storeName: K, items: DbTables[K][]) => {
            if (items.length === 0) {
              return Promise.resolve();
            }

            return dexieTx
              .table(storeName)
              .bulkAdd(items)
              .then(() => void 0);
          },

          put: <K extends StoreName>(storeName: K, item: DbTables[K]) =>
            dexieTx
              .table(storeName)
              .put(item)
              .then(() => void 0),

          bulkPut: <K extends StoreName>(storeName: K, items: DbTables[K][]) => {
            if (items.length === 0) {
              return Promise.resolve();
            }

            return dexieTx
              .table(storeName)
              .bulkPut(items)
              .then(() => void 0);
          },

          delete: <K extends StoreName>(storeName: K, key: DbKey) =>
            dexieTx.table(storeName).delete(key),

          bulkDelete: <K extends StoreName>(storeName: K, keys: DbKey[]) => {
            if (keys.length === 0) {
              return Promise.resolve();
            }

            return dexieTx.table(storeName).bulkDelete(keys);
          },
        }),
      ),
    );
  }

  watchAll<T, K extends StoreName>(storeName: K): Observable<T[]> {
    const db = this.db;

    if (!db) {
      throw new Error('DB not initialized.');
    }

    return from(liveQuery(() => db.table<T>(storeName).toArray()));
  }

  watchAllCombined<T1, T2, K1 extends StoreName, K2 extends StoreName>(
    storeName1: K1,
    storeName2: K2,
  ): Observable<[T1[], T2[]]> {
    const db = this.db;

    if (!db) {
      throw new Error('DB not initialized.');
    }

    return from(
      liveQuery(() =>
        Promise.all([db.table<T1>(storeName1).toArray(), db.table<T2>(storeName2).toArray()]),
      ),
    );
  }
}
