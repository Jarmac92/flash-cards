import { Injectable } from "@angular/core";
import { Observable } from "rxjs";
import { DbKey, DbTables, StoreName } from "../types";

@Injectable()
export abstract class DbService
{
    abstract createDB(): Promise<void>;

    abstract get<K extends StoreName>(storeName: K, key: DbKey) : Observable<DbTables[K] | undefined>;
    abstract bulkGet<K extends StoreName>(storeName: K, keys: DbKey[]) : Observable<(DbTables[K] | undefined)[]>;
    abstract getAll<K extends StoreName>(storeName: K) : Observable<DbTables[K][]>;

    abstract add<K extends StoreName>(storeName: K, item: DbTables[K]): Observable<void>;
    abstract bulkAdd<K extends StoreName>(storeName: K, items: DbTables[K][]): Observable<void>;

    abstract put<K extends StoreName>(storeName: K, item: DbTables[K]): Observable<void>;
    abstract bulkPut<K extends StoreName>(storeName: K, items: DbTables[K][]): Observable<void>;

    abstract delete<K extends StoreName>(storeName: K, key: DbKey): Observable<void>;
    abstract bulkDelete<K extends StoreName>(storeName: K, keys: DbKey[]): Observable<void>;
}