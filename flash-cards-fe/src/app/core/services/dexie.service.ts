import { Injectable } from '@angular/core';
import { DbService } from './db.service';
import { Dexie } from 'dexie';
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

    this.db = new Dexie('FlashCardsDB');

    this.db.version(this.version).stores({
      cards: '&id',
      blocks: '&id, cardId',
      progress: '[cardId+deckId+deckListId], cardId, deckId, deckListId',
      deckCards: '[deckId+cardId], deckId, cardId, difficulty',
      deckChildren: '[parentDeckId+childDeckId], parentDeckId, childDeckId',
      deck: '&id, type',
      settings: '&key',
      queue: '&id',
      images: '&id, mimeType'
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

  getAll<K extends StoreName>(storeName: K) : Observable<DbTables[K][]> {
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
}
