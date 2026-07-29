import { Injectable } from '@angular/core';
import { DeckChild } from '../models';
import { BehaviorSubject, map, Observable, tap } from 'rxjs';
import { DbService } from '../../../core/services';

@Injectable({
  providedIn: 'root',
})
export class DeckChildService {
  private deckChildren = new BehaviorSubject<DeckChild[]>([]);
  public deckChildren$ = this.deckChildren.asObservable();

  private deckChildrenByParentMap = new Map<string, DeckChild[]>();

  constructor(private db: DbService) {}

  refresh(): Observable<void> {
    return this.db.getAll('deckChildren').pipe(
      tap((deckChildren) => {
        this.deckChildren.next(deckChildren);
        this.deckChildrenByParentMap = this.createDeckChildrenByParentMap(deckChildren);
      }),
      map(() => void 0),
    );
  }

  createDeckChildrenByParentMap(deckChildren: DeckChild[]): Map<string, DeckChild[]> {
    const deckChildrenMap = new Map<string, DeckChild[]>();

    for (let deckChild of deckChildren) {
      deckChildrenMap.get(deckChild.parentDeckId)?.push(deckChild) ??
        deckChildrenMap.set(deckChild.parentDeckId, [deckChild]);
    }

    return deckChildrenMap;
  }

  getDeckChildrenByParent(deckId: string): DeckChild[] {
    return this.deckChildrenByParentMap.get(deckId) ?? [];
  }
}
