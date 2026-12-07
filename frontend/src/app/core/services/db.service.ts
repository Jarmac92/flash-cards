import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { DbKey, DbTables, StoreName } from '../types';

@Injectable()
export abstract class DbService {
  abstract createDB(): Promise<void>;

  abstract get<K extends StoreName>(storeName: K, key: DbKey): Observable<DbTables[K] | undefined>;
  abstract bulkGet<K extends StoreName>(
    storeName: K,
    keys: DbKey[],
  ): Observable<(DbTables[K] | undefined)[]>;
  abstract getAll<K extends StoreName>(storeName: K): Observable<DbTables[K][]>;

  abstract add<K extends StoreName>(storeName: K, item: DbTables[K]): Observable<void>;
  abstract bulkAdd<K extends StoreName>(storeName: K, items: DbTables[K][]): Observable<void>;

  abstract put<K extends StoreName>(storeName: K, item: DbTables[K]): Observable<void>;
  abstract bulkPut<K extends StoreName>(storeName: K, items: DbTables[K][]): Observable<void>;

  abstract delete<K extends StoreName>(storeName: K, key: DbKey): Observable<void>;
  abstract bulkDelete<K extends StoreName>(storeName: K, keys: DbKey[]): Observable<void>;

  abstract transaction<T>(
    storeNames: StoreName[],
    operation: (tx: DbTransaction) => Promise<T>,
  ): Observable<T>;

  abstract watchAll<T, K extends StoreName>(storeName: K): Observable<T[]>;
  abstract watchAllCombined<T1, T2, K1 extends StoreName, K2 extends StoreName>(
    storeName1: K1,
    storeName2: K2,
  ): Observable<[T1[], T2[]]>;
}

export interface DbTransaction {
  clear<K extends StoreName>(storeName: K): Promise<void>;
  add<K extends StoreName>(storeName: K, item: DbTables[K]): Promise<void>;
  bulkAdd<K extends StoreName>(storeName: K, items: DbTables[K][]): Promise<void>;
  put<K extends StoreName>(storeName: K, item: DbTables[K]): Promise<void>;
  bulkPut<K extends StoreName>(storeName: K, items: DbTables[K][]): Promise<void>;
  delete<K extends StoreName>(storeName: K, key: DbKey): Promise<void>;
  bulkDelete<K extends StoreName>(storeName: K, keys: DbKey[]): Promise<void>;
}
